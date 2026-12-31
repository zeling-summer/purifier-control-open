using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MiPurifierNext
{
    /// <summary>
    /// 温控策略离线仿真与自检：纯数学闭环热模型，不联网、不读设备、不改 config.json。
    /// 用法：净控开源版.exe -SimulateTemp  →  输出用户数据目录下的 logs\温控策略模拟报告.txt
    /// </summary>
    public static class TempSimulator
    {
        private static string F1(double v) { return v.ToString("N1", CultureInfo.InvariantCulture); }
        private static string F0(double v) { return v.ToString("N0", CultureInfo.InvariantCulture); }

        private static string StateLabel(PurifierState s)
        {
            if (s == PurifierState.Hot) return "强档";
            if (s == PurifierState.Low) return "轻档";
            return "睡眠";
        }

        /// <summary>原样复刻 v1.5.10 DecideTemp 的非游戏分支，驱动时间为外部仿真秒。</summary>
        private sealed class LegacyModel
        {
            public PurifierState State = PurifierState.Cool;
            private double _hotSec, _coolSec;
            private readonly List<double[]> _hist = new List<double[]>();

            public PurifierState Step(AppConfig cfg, double nowSec, double dt, double slow, double? rawC,
                double? cpuLoad, double? gpuUtil)
            {
                double onC = cfg.GetNum("control.tempOnC", 68);
                double offC = cfg.GetNum("control.tempOffC", 64);
                double riseC = cfg.GetNum("control.tempRiseC", 4);
                int riseWin = cfg.GetInt("control.tempRiseWindowSec", 120);
                double highC = cfg.GetNum("control.tempHighC", 81);
                int confirm = cfg.GetInt("control.tempConfirmSec", 8);
                int coolSec = cfg.GetInt("control.tempCoolSec", 12);
                double dropC = cfg.GetNum("control.tempCoolDropC", 5);
                double loadUp = cfg.GetNum("control.cpuLoadUpPct", 85);
                double gpuUp = cfg.GetNum("control.gpuUtilUpPct", 85);
                double rawFloor = cfg.GetNum("control.tempRawFloorC", 68);

                _hist.Add(new double[] { nowSec, slow });
                while (_hist.Count > 0 && (nowSec - _hist[0][0]) > 180) _hist.RemoveAt(0);
                double baseVal = slow, peak = slow;
                for (int i = 0; i < _hist.Count; i++)
                {
                    double age = nowSec - _hist[i][0];
                    if (age < 0 || age > riseWin) continue;
                    if (_hist[i][1] < baseVal) baseVal = _hist[i][1];
                    if (_hist[i][1] > peak) peak = _hist[i][1];
                }
                double rise = slow - baseVal;
                double drop = peak - slow;
                bool loadHigh = (cpuLoad.HasValue && cpuLoad.Value >= loadUp) ||
                                (gpuUtil.HasValue && gpuUtil.Value >= gpuUp);
                bool rawOk = !rawC.HasValue || rawC.Value >= rawFloor;
                bool hotNow = loadHigh || (slow >= highC) || (rawOk && slow >= onC && rise >= riseC);
                bool coolNow = slow <= offC || drop >= dropC;
                if (hotNow) _hotSec += dt; else _hotSec = 0;
                if (coolNow) _coolSec += dt; else _coolSec = 0;

                if (State == PurifierState.Hot)
                {
                    int needCool = (drop >= dropC && slow < onC) ? 3 : coolSec;
                    if (_coolSec >= needCool) { State = PurifierState.Cool; return State; }
                    return State;
                }
                int needHot = (slow >= highC) ? 3 : confirm;
                if (_hotSec >= needHot) State = PurifierState.Hot;
                return State;
            }
        }

        private static double WorkloadHeat(int t)
        {
            if (t < 180) return 0.39;          // 空闲
            if (t < 420) return 0.50;          // 轻办公
            if (t < 720) return 0.56;          // 中度负载
            if (t < 1260) return 0.74;         // 持续重载（游戏负载强度，不走游戏名单锁）
            if (t < 1500) return 0.42;         // 卸载回落
            if (t < 1800) return ((t - 1500) / 20 % 2 == 0) ? 0.38 : 0.55; // 脉冲负载（考抗抖动）
            return 0.38;                       // 夜间低负载恢复
        }

        private static void WorkloadLoad(int t, out double cpu, out double gpu)
        {
            if (t < 180) { cpu = 8; gpu = 5; }
            else if (t < 420) { cpu = 22; gpu = 12; }
            else if (t < 720) { cpu = 45; gpu = 40; }
            else if (t < 1260) { cpu = 92; gpu = 95; }
            else if (t < 1500) { cpu = 18; gpu = 10; }
            else if (t < 1800)
            {
                if ((t - 1500) / 20 % 2 == 0) { cpu = 10; gpu = 6; } else { cpu = 70; gpu = 55; }
            }
            else { cpu = 6; gpu = 4; }
        }

        private sealed class SimResult
        {
            public string Name;
            public double PeakTemp, AvgTemp;
            public int SecAbove75, SecAbove78, SecAbove72Heavy, FirstHotDelay, Switches;
            public int SecCool, SecLow, SecHot;
            public List<string> Events = new List<string>();
        }

        private static SimResult RunClosedLoop(string name, AppConfig baseCfg, int mode)
        {
            // mode: 0=原版复刻, 1=新智能 3 档, 2=新智能 2 档
            AppConfig cfg = new AppConfig(baseCfg.FilePath);
            if (mode == 2) cfg.Set("control.stStages", 2);

            LegacyModel legacy = new LegacyModel();
            SmartTempEngine smart = new SmartTempEngine();
            smart.Reset();

            const int totalSec = 2400;
            double plantT = 58.0;
            Random rng = new Random(20261225); // 固定随机种子，三组对照受完全相同的噪声
            List<double> slowBuf = new List<double>();
            PurifierState prevState = PurifierState.Cool;

            SimResult res = new SimResult { Name = name };
            double sumT = 0;
            bool firstHotSeen = false;

            for (int t = 0; t < totalSec; t++)
            {
                double heat = WorkloadHeat(t);
                double cpuL, gpuL;
                WorkloadLoad(t, out cpuL, out gpuL);
                string gameName = null; // 纯温控压力测试，不借游戏锁直达强档

                // 先按当前档位推进物理热模型 1 秒（净化器循环室温空气对进风/机身散热为温和增益）
                double factor = prevState == PurifierState.Cool ? 1.0 : (prevState == PurifierState.Low ? 1.10 : 1.32);
                plantT += (heat - 0.012 * factor * (plantT - 26.0)) * 1.0;

                double raw = plantT + (rng.NextDouble() - 0.5) * 0.9;
                slowBuf.Add(raw);
                while (slowBuf.Count > 8) slowBuf.RemoveAt(0);
                List<double> sorted = new List<double>(slowBuf);
                sorted.Sort();
                double slow = sorted[sorted.Count / 2];

                PurifierState next;
                string reason;
                if (mode == 0)
                {
                    next = legacy.Step(cfg, t, 1.0, slow, raw, cpuL, gpuL);
                    reason = "原版规则";
                }
                else
                {
                    PolicyDecision d = smart.Decide(cfg, t, 1.0, new TempInput
                    {
                        SlowC = slow, CpuRaw = raw, GpuC = plantT, CpuLoad = cpuL, GpuLoad = gpuL, GameName = gameName
                    });
                    next = d.State;
                    reason = d.Reason;
                }

                if (next != prevState)
                {
                    res.Switches++;
                    if (res.Events.Count < 36)
                    {
                        res.Events.Add(string.Format(CultureInfo.InvariantCulture,
                            "  {0:D2}:{1:D2}  {2}→{3}  慢中值 {4}°C  ({5})",
                            t / 60, t % 60, StateLabel(prevState), StateLabel(next), F1(slow), reason));
                    }
                    prevState = next;
                }

                sumT += plantT;
                if (plantT > res.PeakTemp) res.PeakTemp = plantT;
                if (plantT >= 75) res.SecAbove75++;
                if (plantT >= 78) res.SecAbove78++;
                if (t >= 720 && t < 1260 && plantT >= 72) res.SecAbove72Heavy++;
                if (!firstHotSeen && t >= 720 && prevState == PurifierState.Hot)
                {
                    res.FirstHotDelay = t - 720;
                    firstHotSeen = true;
                }
                if (prevState == PurifierState.Cool) res.SecCool++;
                else if (prevState == PurifierState.Low) res.SecLow++;
                else res.SecHot++;
            }
            res.AvgTemp = sumT / totalSec;
            return res;
        }

        public static void RunAndSave(string rootDir, string configPath)
        {
            AppConfig baseCfg = new AppConfig(configPath);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("======== 净控开源版 温控策略离线仿真与自检报告 ========");
            sb.AppendLine("生成时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("说明：纯数学模型运行，未连接净化器、未读写设备、未修改 config.json；固定随机种子保证三组策略受相同噪声。");
            sb.AppendLine();

            // 一、定点单元测试（基于 SmartTempEngine 与生产 PolicyEngine）
            int pass = 0, fail = 0;
            List<string> utLines = new List<string>();
            Action<bool, string> check = delegate(bool ok, string text)
            {
                if (ok) pass++; else fail++;
                utLines.Add((ok ? "[PASS] " : "[FAIL] ") + text);
            };

            AppConfig uc = new AppConfig(configPath);

            // UT1：游戏锁立即强档 + 退出后冷却保持 + 冷却结束后回落
            SmartTempEngine e1 = new SmartTempEngine();
            PolicyDecision d = e1.Decide(uc, 0, 1, new TempInput { SlowC = 58, GameName = "cs2.exe" });
            bool ut1a = d.State == PurifierState.Hot && d.ForceNow && e1.State == PurifierState.Hot;
            bool ut1b = true;
            for (int t = 1; t <= 9; t++) e1.Decide(uc, t, 1, new TempInput { SlowC = 58 });
            ut1b = e1.State == PurifierState.Hot; // 退出游戏后第 9 秒仍在冷却期
            for (int t = 10; t <= 40; t++) e1.Decide(uc, t, 1, new TempInput { SlowC = 58 });
            check(ut1a && ut1b && e1.State == PurifierState.Cool,
                "游戏锁：第 1 秒立即强档（ForceNow=" + d.ForceNow + "），退出 9 秒仍强档，冷却结束回落→" + StateLabel(e1.State));

            // UT2：极限高温立即保护
            SmartTempEngine e2 = new SmartTempEngine();
            PolicyDecision d2 = e2.Decide(uc, 0, 1, new TempInput { SlowC = 85 });
            check(d2.State == PurifierState.Hot && d2.ForceNow, "极限高温 85°C 首帧 0 确认直进强档且 ForceNow=true");

            // UT3：高温保护线确认（guardC=79，guardSec=2）
            SmartTempEngine e3 = new SmartTempEngine();
            e3.Decide(uc, 0, 1, new TempInput { SlowC = 80.5 });
            PurifierState s3a = e3.State;
            e3.Decide(uc, 1, 1, new TempInput { SlowC = 80.5 });
            e3.Decide(uc, 2, 1, new TempInput { SlowC = 80.5 });
            check(s3a == PurifierState.Cool && e3.State == PurifierState.Hot, "高温保护 80.5°C：1 秒未误触，2 秒确认后进入强档");

            // UT4：Reset 清空计时与趋势窗口（66.2°C 恒值持续 3s，未到 6s 确认线）
            SmartTempEngine e4 = new SmartTempEngine();
            for (int t = 0; t < 3; t++) e4.Decide(uc, t, 1, new TempInput { SlowC = 66.2 });
            double upBefore = e4.UpSeconds;
            e4.Reset();
            check(upBefore > 0 && e4.UpSeconds == 0 && e4.DownSeconds == 0, "Reset 前已有升档计时（" + F1(upBefore) + "s），Reset 后全部清零");

            // UT5：tempLegacy 游戏锁修复（生产 PolicyEngine 首帧立即 Hot）
            PolicyEngine pe = new PolicyEngine();
            PolicyDecision dl = pe.DecideTemp(uc, 58, 58, 10, 10, "cs2.exe");
            check(dl.State == PurifierState.Hot && dl.Reason == "游戏锁", "tempLegacy（经典两态）游戏锁首帧即 Hot，不再被旧 !gameHot 条件卡死");

            // UT6：负载软辅助分级（低温高负载只到轻档，不直接拉 4 档）
            SmartTempEngine e6 = new SmartTempEngine();
            for (int t = 0; t <= 20; t++)
                e6.Decide(uc, t, 1, new TempInput { SlowC = 60, CpuRaw = 60, CpuLoad = 95 });
            check(e6.State == PurifierState.Low, "CPU 60°C 但持续 95% 负载 → 只升到轻档（" + StateLabel(e6.State) + "），避免短暂 CPU 突发拉满 4 档");

            // UT7：确认计时抗毛刺渗漏（leakRate=1.5 对比 0 硬清零）+ 长冷却完全清零不误触发
            {
                AppConfig c7a = new AppConfig(configPath);
                c7a.Set("control.stSmoothWindowSec", 4);
                c7a.Set("control.stLowConfirmSec", 10);
                c7a.Set("control.stConfirmLeakRate", 1.5);
                AppConfig c7b = new AppConfig(configPath);
                c7b.Set("control.stSmoothWindowSec", 4);
                c7b.Set("control.stLowConfirmSec", 10);
                c7b.Set("control.stConfirmLeakRate", 0);

                SmartTempEngine eLeaky = new SmartTempEngine(), eHard = new SmartTempEngine();
                eLeaky.Reset(); eHard.Reset();
                int tLeaky = -1, tHard = -1;
                for (int t = 0; t <= 40; t++)
                {
                    double temp = (t < 7 || t >= 11) ? 67.0 : 59.0; // 67°C 7s → 59°C 4s 短暂掉线（滤波信号跌破后恢复）→ 67°C
                    if (tLeaky < 0)
                    {
                        eLeaky.Decide(c7a, t, 1, new TempInput { SlowC = temp, CpuRaw = temp, CpuLoad = 10, GpuLoad = 5 });
                        if (eLeaky.State == PurifierState.Low) tLeaky = t;
                    }
                    if (tHard < 0)
                    {
                        eHard.Decide(c7b, t, 1, new TempInput { SlowC = temp, CpuRaw = temp, CpuLoad = 10, GpuLoad = 5 });
                        if (eHard.State == PurifierState.Low) tHard = t;
                    }
                }
                SmartTempEngine eLong = new SmartTempEngine();
                eLong.Reset();
                for (int t = 0; t < 6; t++) eLong.Decide(c7a, t, 1, new TempInput { SlowC = 67.0, CpuLoad = 10, GpuLoad = 5 });
                for (int t = 6; t < 30; t++) eLong.Decide(c7a, t, 1, new TempInput { SlowC = 59.0, CpuLoad = 10, GpuLoad = 5 });
                bool longCleared = eLong.UpSeconds == 0 && eLong.State == PurifierState.Cool;
                check(tLeaky > 0 && tHard > 0 && tLeaky < tHard && longCleared,
                    "抗毛刺渗漏确认：滤波信号短暂跌破阈值数秒后恢复，轻档触发第 " + tLeaky + " 秒（渗漏）vs 第 " + tHard + " 秒（硬清零）；长冷却 24 秒后进度清零=" + longCleared);
            }

            // UT8：快速斜率窗口对突发升温领先于 30 秒趋势斜率
            {
                SmartTempEngine e8 = new SmartTempEngine();
                e8.Reset();
                bool sawLead = false, sawFastLine = false;
                for (int t = 0; t <= 80; t++)
                {
                    double temp = t < 60 ? 58.0 : 58.0 + (t - 59) * 0.65;
                    e8.Decide(uc, t, 1, new TempInput { SlowC = temp, CpuRaw = temp, CpuLoad = 60, GpuLoad = 30 });
                    if (t >= 65 && e8.LastFastSlopeCPerMin > e8.LastSlopeCPerMin) sawLead = true;
                    if (t >= 65 && e8.LastFastSlopeCPerMin >= 8) sawFastLine = true;
                }
                check(sawLead && sawFastLine, "快速斜率窗口：平台后突发升温时快速斜率领先 30s 趋势斜率，并快速越过 8°C/分 阈值（当前快斜率 " +
                    e8.LastFastSlopeCPerMin.ToString("N1", CultureInfo.InvariantCulture) + " / 趋势 " +
                    e8.LastSlopeCPerMin.ToString("N1", CultureInfo.InvariantCulture) + "°C/分）");
            }

            // UT9：负载辅助释放保持（掉载后 loadReleaseSec 秒内 latch 仍有效，超时自动释放）
            {
                AppConfig c9 = new AppConfig(configPath);
                c9.Set("control.stLoadConfirmSec", 5);
                c9.Set("control.stLoadReleaseSec", 25);
                c9.Set("control.stLowConfirmSec", 25);
                c9.Set("control.stLowOnC", 80); // 故意抬高温度进线，仅靠 loadBoost 驱动进轻档

                SmartTempEngine eKeep = new SmartTempEngine();
                eKeep.Reset();
                for (int t = 0; t <= 29; t++)
                {
                    double load = t < 6 ? 95 : 40; // 第 6 秒掉到 40%（低于 loadHighPct 85），但仍在 25s 释放保持窗口内
                    eKeep.Decide(c9, t, 1, new TempInput { SlowC = 60, CpuRaw = 60, CpuLoad = load, GpuLoad = 10 });
                }

                AppConfig c9b = new AppConfig(configPath);
                c9b.Set("control.stLoadConfirmSec", 5);
                c9b.Set("control.stLoadReleaseSec", 25);
                c9b.Set("control.stLowConfirmSec", 40); // 40s 确认长于 25s 释放保持，单独证明保持到期后会释放
                c9b.Set("control.stLowOnC", 80);

                SmartTempEngine eExpire = new SmartTempEngine();
                eExpire.Reset();
                for (int t = 0; t <= 60; t++)
                {
                    double load = t < 6 ? 95 : 40;
                    eExpire.Decide(c9b, t, 1, new TempInput { SlowC = 60, CpuRaw = 60, CpuLoad = load, GpuLoad = 10 });
                }
                check(eKeep.State == PurifierState.Low && eExpire.State == PurifierState.Cool && eExpire.UpSeconds == 0,
                    "负载辅助释放保持：负载降到 40% 后释放保持期内仍可靠辅助进轻档（" + StateLabel(eKeep.State) + "），超过 25s 释放保持后自动交还温度判定并清零进度（" + StateLabel(eExpire.State) + "）");
            }

            // UT10：负向旧趋势不否决已达标的当前信号（信号达标即开始累计升档计时，不等预测回正）
            {
                AppConfig c10 = new AppConfig(configPath);
                c10.Set("control.stSmoothWindowSec", 4);
                c10.Set("control.stLowOnC", 66);
                c10.Set("control.stHighOnC", 80);
                c10.Set("control.stLowConfirmSec", 6);
                c10.Set("control.stConfirmLeakRate", 0);
                SmartTempEngine e10 = new SmartTempEngine();
                e10.Reset();
                bool sawSignalAbovePredBelow = false;
                int sigTicks = 0, triggerAt = -1;
                for (int t = 0; t <= 40; t++)
                {
                    double temp = t < 20 ? 64.0 : (t < 24 ? 55.0 : 67.0);
                    e10.Decide(c10, t, 1, new TempInput { SlowC = temp, CpuRaw = temp, CpuLoad = 10, GpuLoad = 5 });
                    if (e10.State == PurifierState.Cool && e10.LastSignalC >= 66.0 - 1e-6)
                    {
                        sigTicks++;
                        if (e10.LastPredictedC < 66.0) sawSignalAbovePredBelow = true;
                    }
                    if (e10.State == PurifierState.Low) { triggerAt = t; break; }
                }
                check(sawSignalAbovePredBelow && triggerAt > 0 && sigTicks <= 6,
                    "信号优先于负向外推：信号已回到 ≥66°C 而预测仍 <66°C 的场景出现，信号持续达标后第 " + sigTicks + " 拍（确认线 6 秒）进入轻档，未被旧降温斜率拖延");
            }

            // UT11：经典两态核心（temp2）严格两态 + 原版 8s 升幅确认与 64°C 降档
            {
                AppConfig c11 = new AppConfig(configPath);
                c11.Set("control.tempOnC", 68); c11.Set("control.tempOffC", 64);
                c11.Set("control.tempRiseC", 4); c11.Set("control.tempRiseWindowSec", 120);
                c11.Set("control.tempConfirmSec", 8); c11.Set("control.tempCoolSec", 12);
                c11.Set("control.tempHighC", 81); c11.Set("control.tempRawFloorC", 68);
                c11.Set("control.cpuLoadUpPct", 85); c11.Set("control.gpuUtilUpPct", 85);
                TwoStateTempEngine t11 = new TwoStateTempEngine(); t11.ResetAll();
                bool everLow = false;
                for (int t = 0; t < 5; t++) everLow |= t11.Decide(c11, 1.0, 60.0, 60.0, 10, 10, null).State == PurifierState.Low;
                bool stayedCool7 = true;
                for (int t = 0; t < 7; t++)
                    if (t11.Decide(c11, 1.0, 68.5, 68.5, 20, 20, null).State != PurifierState.Cool) stayedCool7 = false;
                bool hotAt8 = t11.Decide(c11, 1.0, 68.5, 68.5, 20, 20, null).State == PurifierState.Hot;
                // 降到 63.8°C（≤64 触发常规降档计时，回跌 4.7<5 不触发急跌快退）持续 11s 应仍 Hot，第 12s 回 Cool
                bool stayedHot11 = true;
                for (int t = 0; t < 11; t++) if (t11.Decide(c11, 1.0, 63.8, 63.8, 10, 10, null).State != PurifierState.Hot) stayedHot11 = false;
                bool coolAt12 = t11.Decide(c11, 1.0, 63.8, 63.8, 10, 10, null).State == PurifierState.Cool;
                for (int t = 0; t < 15; t++) everLow |= t11.Decide(c11, 1.0, 71.0, 71.0, 10, 10, null).State == PurifierState.Low;
                check(!everLow && stayedCool7 && hotAt8 && stayedHot11 && coolAt12,
                    "temp2 经典两态核心：68.5°C(+8.5°C升幅) 前 7 秒不升、第 8 秒升强档；63.8°C(常规降温) 前 11 秒不降、第 12 秒回睡眠；全程无轻档(" + !everLow + ")");
            }

            // UT12：temp2 原版急跌快退（回跌≥5°C且<68°C 持续 3s 退）+ 游戏锁立即强档
            {
                AppConfig c12 = new AppConfig(configPath);
                c12.Set("control.tempCoolSec", 12); c12.Set("control.tempCoolDropC", 5); c12.Set("control.tempOnC", 68);
                TwoStateTempEngine t12 = new TwoStateTempEngine(); t12.ResetAll();
                t12.Decide(c12, 1.0, 60.0, 60.0, 10, 10, null);
                for (int t = 0; t < 8; t++) t12.Decide(c12, 1.0, 70.0, 70.0, 10, 10, null);
                for (int t = 0; t < 10; t++) t12.Decide(c12, 1.0, 74.0, 74.0, 10, 10, null); // 升到 Hot，峰值 74
                bool inHot = t12.State == PurifierState.Hot;
                t12.Decide(c12, 1.0, 65.0, 65.0, 10, 10, null);
                t12.Decide(c12, 1.0, 65.0, 65.0, 10, 10, null);
                bool hotAtDrop2 = t12.State == PurifierState.Hot;
                bool coolAtDrop3 = t12.Decide(c12, 1.0, 65.0, 65.0, 10, 10, null).State == PurifierState.Cool; // 峰值 74 回跌 9≥5 且 65<68 -> 3s 快退
                TwoStateTempEngine t12b = new TwoStateTempEngine(); t12b.ResetAll();
                PolicyDecision gd = t12b.Decide(c12, 1.0, 55.0, 55.0, 5, 5, "cs2.exe");
                check(inHot && hotAtDrop2 && coolAtDrop3 && gd.State == PurifierState.Hot && gd.ForceNow,
                    "temp2 急跌快退：峰值 74°C 跌到 65°C（回跌 9°C）第 2 秒仍强档、第 3 秒快退回睡眠；游戏锁首帧立即强档");
            }

            sb.AppendLine("一、定点单元自检（通过 " + pass + " / " + (pass + fail) + "）");
            foreach (string s in utLines) sb.AppendLine(s);
            sb.AppendLine();

            // 二、开环慢温升盲区对照（58→69°C，8 分钟缓升，120 秒升幅不足 4°C）
            {
                LegacyModel lm = new LegacyModel();
                SmartTempEngine sm = new SmartTempEngine();
                sm.Reset();
                PurifierState lState = PurifierState.Cool, sState = PurifierState.Cool;
                int lFirstMove = -1, sFirstLow = -1;
                for (int t = 0; t < 600; t++)
                {
                    double sig = t < 480 ? 58.0 + (11.0 * t / 480.0) : 69.0;
                    lState = lm.Step(baseCfg, t, 1, sig, sig, 20, 10);
                    PolicyDecision sd = sm.Decide(baseCfg, t, 1, new TempInput { SlowC = sig, CpuRaw = sig, CpuLoad = 20, GpuLoad = 10 });
                    sState = sd.State;
                    if (lFirstMove < 0 && lState != PurifierState.Cool) lFirstMove = t;
                    if (sFirstLow < 0 && sState == PurifierState.Low) sFirstLow = t;
                }
                sb.AppendLine("二、开环盲区对照：温度从 58°C 缓慢爬升到 69°C（历时 8 分钟，120 秒内升幅 <4°C）");
                sb.AppendLine("  原版 v1.5.10 规则：全程是否离开睡眠 = " + (lFirstMove >= 0 ? ("是，第 " + lFirstMove + " 秒") : "否，600 秒后仍卡在睡眠（升幅条件凑不够 4°C）") + "，最终 " + StateLabel(lState));
                sb.AppendLine("  新智能温控 3 档 ：第 " + sFirstLow + " 秒进入轻档主动压温，最终 " + StateLabel(sState));
                sb.AppendLine();
            }

            // 三、闭环热模型对比（40 分钟复合工况）
            sb.AppendLine("三、闭环热模型对比（40 分钟：空闲→轻办公→中载→9 分钟持续重载→卸载→5 分钟脉冲负载→恢复）");
            sb.AppendLine("热模型假设：睡眠档冷却系数 1.00、轻档（最爱 2）1.10、强档（最爱 4）1.32（净化器循环室温空气对进风的温和增益）；慢中值取 8 点滑动中值并叠加 ±0.45°C 传感器噪声。");
            SimResult r0 = RunClosedLoop("原版 v1.5.10 两态规则", baseCfg, 0);
            SimResult r1 = RunClosedLoop("新智能温控 3 档（默认）", baseCfg, 1);
            SimResult r2 = RunClosedLoop("新智能温控 2 档（stStages=2）", baseCfg, 2);
            List<SimResult> all = new List<SimResult> { r0, r1, r2 };

            sb.AppendLine();
            sb.AppendLine(string.Format("{0,-28} {1,8} {2,8} {3,9} {4,10} {5,8} {6,14}",
                "策略", "峰值°C", "均温°C", "≥75°C秒", "重载≥72°C", "切档次", "睡眠/轻/强占比"));
            foreach (SimResult r in all)
            {
                string mix = string.Format("{0:0}%/{1:0}%/{2:0}%", r.SecCool / 24.0, r.SecLow / 24.0, r.SecHot / 24.0);
                sb.AppendLine(string.Format("{0,-28} {1,8} {2,8} {3,9} {4,10} {5,8} {6,14}",
                    r.Name, F1(r.PeakTemp), F1(r.AvgTemp), F0(r.SecAbove75), F0(r.SecAbove72Heavy), F0(r.Switches), mix));
            }
            sb.AppendLine();
            sb.AppendLine("重载开始后首次进入强档耗时：原版=" + r0.FirstHotDelay + " 秒，智能 3 档=" + r1.FirstHotDelay + " 秒，智能 2 档=" + r2.FirstHotDelay + " 秒");
            sb.AppendLine();

            foreach (SimResult r in all)
            {
                sb.AppendLine("—— " + r.Name + " 切档明细（共 " + r.Switches + " 次，前 36 次）——");
                foreach (string ev in r.Events) sb.AppendLine(ev);
                sb.AppendLine();
            }

            string logDir = AppPaths.LogDirectory(rootDir);
            if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
            string outPath = Path.Combine(logDir, "温控策略模拟报告.txt");
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));

            Console.WriteLine(sb.ToString());
            Environment.ExitCode = (fail == 0) ? 0 : 2;
        }
    }
}
