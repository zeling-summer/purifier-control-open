using System;
using System.Collections.Generic;
using System.Globalization;

namespace MiPurifierNext
{
    /// <summary>
    /// 经典两态温控核心（strategy = "temp2"，默认启用）。
    /// 核心严格以原版 v1.5.10 Get-DesiredStateByTemp（"回到 1.2.6 的判定手感"）为蓝本：
    ///  - 升档①：慢中值 ≥ tempOnC(68) 且相对近 tempRiseWindowSec(120)s 低点升幅 ≥ tempRiseC(4)°C，连续 tempConfirmSec(8)s；
    ///  - 升档②：CPU 负载 ≥ cpuLoadUpPct(85%) 或 GPU 占用 ≥ gpuUtilUpPct(85%)，连续 tempConfirmSec(8)s；
    ///  - 升档③：绝对高温 ≥ tempHighC(81)°C 只需 3 秒快确认（不受 rawFloor 阻挡），且 ForceNow 立即下发；
    ///  - 升档④：游戏名单进程运行立即强档（ForceNow），退出后再保 gameCooldownSec(10)s 强档；
    ///  - 降档：慢中值 ≤ tempOffC(64) 或较峰值回跌 ≥ tempCoolDropC(5)°C 持续 tempCoolSec(12)s；
    ///          其中「回跌 ≥ dropC 且慢中值 < onC」触发原版「突然升高又掉下来」3 秒快退。
    /// 只输出睡眠（Cool）与强档（Hot），不产生轻档。纯内存计算、虚拟时钟由 dt 累加，便于确定性自检。
    /// </summary>
    public sealed class TwoStateTempEngine
    {
        public PurifierState State = PurifierState.Cool;
        public double HotSeconds;
        public double CoolSeconds;
        public double LastBaseC, LastPeakC, LastRiseC, LastDropC;

        private double _clock;
        private double _gameCooldownUntilSec = -1000000;
        private struct Sample { public double T; public double V; }
        private readonly List<Sample> _hist = new List<Sample>();

        public void ResetTimers()
        {
            HotSeconds = 0;
            CoolSeconds = 0;
            _gameCooldownUntilSec = -1000000;
        }

        public void ClearHistory()
        {
            _hist.Clear();
            LastBaseC = 0; LastPeakC = 0; LastRiseC = 0; LastDropC = 0;
        }

        public void ResetAll()
        {
            ResetTimers();
            ClearHistory();
            _clock = 0;
        }

        private static string F1(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        private static PolicyDecision Wrap(PurifierState st, string reason, bool forceNow)
        {
            return new PolicyDecision { State = st, Source = "temp2", Reason = reason, ForceNow = forceNow };
        }

        public PolicyDecision Decide(AppConfig cfg, double dt, double? slowOpt, double? rawC,
            double? cpuLoad, double? gpuLoad, string gameName)
        {
            if (dt <= 0 || dt > 120) dt = cfg.GetNum("control.sampleIntervalSec", 1);
            _clock += dt;

            double onC = cfg.GetNum("control.tempOnC", 68);
            double offC = cfg.GetNum("control.tempOffC", 64);
            double riseC = cfg.GetNum("control.tempRiseC", 4);
            double riseWin = cfg.GetNum("control.tempRiseWindowSec", 120);
            double highC = cfg.GetNum("control.tempHighC", 81);
            double confirm = cfg.GetNum("control.tempConfirmSec", 8);
            double coolSec = cfg.GetNum("control.tempCoolSec", 12);
            double dropC = cfg.GetNum("control.tempCoolDropC", 5);
            int gameCooldownSec = cfg.GetInt("control.gameCooldownSec", 10);
            double loadUpPct = cfg.GetNum("control.cpuLoadUpPct", 85);
            double gpuUpPct = cfg.GetNum("control.gpuUtilUpPct", 85);
            double rawFloorC = cfg.GetNum("control.tempRawFloorC", 68);
            if (riseWin < 10) riseWin = 10;

            bool gameActive = !string.IsNullOrEmpty(gameName);
            if (gameActive) _gameCooldownUntilSec = _clock + gameCooldownSec;
            bool inGameCooldown = !gameActive && _clock < _gameCooldownUntilSec;

            // 游戏锁（含退出后冷却）：立即强档，ForceNow 绕过最小切换间隔
            if (gameActive || inGameCooldown)
            {
                bool wasHot = State == PurifierState.Hot;
                State = PurifierState.Hot;
                HotSeconds = 0; CoolSeconds = 0;
                string tag = gameActive ? "游戏锁" : ("游戏退出保 " + gameCooldownSec + "s");
                return Wrap(PurifierState.Hot, wasHot ? (tag + "（保持强档）") : (tag + "（立即强档）"), !wasHot);
            }

            if (!slowOpt.HasValue)
                return Wrap(State, "无温度数据，保持当前档位", false);

            double slow = slowOpt.Value;
            _hist.Add(new Sample { T = _clock, V = slow });
            double keepSec = Math.Max(riseWin, 180);
            while (_hist.Count > 0 && (_clock - _hist[0].T) > keepSec) _hist.RemoveAt(0);

            double baseVal = slow, peak = slow;
            for (int i = 0; i < _hist.Count; i++)
            {
                double age = _clock - _hist[i].T;
                if (age < 0 || age > riseWin) continue;
                if (_hist[i].V < baseVal) baseVal = _hist[i].V;
                if (_hist[i].V > peak) peak = _hist[i].V;
            }
            double rise = slow - baseVal;
            double drop = peak - slow;
            LastBaseC = baseVal; LastPeakC = peak; LastRiseC = rise; LastDropC = drop;

            bool loadHigh = (cpuLoad.HasValue && cpuLoad.Value >= loadUpPct) ||
                            (gpuLoad.HasValue && gpuLoad.Value >= gpuUpPct);
            bool rawOk = !rawC.HasValue || rawC.Value >= rawFloorC;
            bool highAbs = slow >= highC;
            bool tempRiseTrig = rawOk && (slow >= onC) && (rise >= riseC);

            bool hotNow = loadHigh || highAbs || tempRiseTrig;
            bool coolNow = (slow <= offC) || (drop >= dropC);

            if (hotNow) HotSeconds += dt; else HotSeconds = 0.0;
            if (coolNow) CoolSeconds += dt; else CoolSeconds = 0.0;

            if (State == PurifierState.Hot)
            {
                double needCool = coolSec;
                if (drop >= dropC && slow < onC) needCool = 3.0; // 原版「突然升高又掉下来」3 秒快退
                if (CoolSeconds >= needCool - 1e-6)
                {
                    State = PurifierState.Cool;
                    string why = (slow <= offC)
                        ? "温度回落 " + F1(slow) + "°C（≤" + F1(offC) + "°C 满 " + (int)Math.Round(coolSec) + "s）"
                        : "峰值回跌 " + F1(drop) + "°C" + (needCool <= 3.1 ? "（急跌快退）" : "（持续确认）");
                    return Wrap(PurifierState.Cool, why + " → 睡眠", false);
                }
                string holdWhy = coolNow ? ("降温确认中 " + (int)Math.Floor(CoolSeconds + 1e-6) + "/" + (int)needCool + "s") : "温度仍偏高";
                return Wrap(PurifierState.Hot, "保持强档（慢中值 " + F1(slow) + "°C · " + holdWhy + "）", false);
            }

            double needHot = highAbs ? 3.0 : confirm;
            if (HotSeconds >= needHot - 1e-6)
            {
                State = PurifierState.Hot;
                string why;
                if (highAbs) why = "绝对高温 " + F1(slow) + "°C（≥" + F1(highC) + "°C）";
                else if (loadHigh && !tempRiseTrig) why = "负载升高（CPU " + (cpuLoad.HasValue ? F1(cpuLoad.Value) : "--") + "% / GPU " + (gpuLoad.HasValue ? F1(gpuLoad.Value) : "--") + "%）";
                else why = "温度升幅触发（慢中值 " + F1(slow) + "°C，" + (int)riseWin + "s 升幅 +" + F1(rise) + "°C）";
                return Wrap(PurifierState.Hot, why + " → 强档", highAbs);
            }

            string coolWhy = "保持睡眠（慢中值 " + F1(slow) + "°C";
            if (tempRiseTrig) coolWhy += "，升档确认中 " + (int)Math.Floor(HotSeconds + 1e-6) + "/" + (int)Math.Round(needHot) + "s";
            else if (slow >= onC) coolWhy += "，升幅 +" + F1(rise) + "°C 未满 +" + F1(riseC) + "°C";
            coolWhy += "）";
            return Wrap(PurifierState.Cool, coolWhy, false);
        }
    }
}
