using System;
using System.Globalization;

namespace MiPurifierNext
{
    public sealed class TempInput
    {
        public double? SlowC;     // 慢中值温度（Combined=max(CPU,GPU) 的 8 点中值）
        public double? CpuRaw;    // 瞬时 CPU 温度
        public double? GpuC;      // GPU 温度
        public double? CpuLoad;   // CPU 负载短窗均值 %
        public double? GpuLoad;   // GPU 占用短窗均值 %
        public string GameName;   // 命中的游戏进程名（null/空 = 未命中）
    }

    /// <summary>
    /// 净控开源版温控（st* 参数全部可在 config.json 调整）。
    /// 设计目标：提前感知升温、档位平滑过渡、抗临界抖动、负载辅助不吵闹、高温保护不受阻。
    /// 纯内存计算，nowSec / dt 由调用方传入，便于确定性模拟与单元自检；不触碰设备或系统时钟。
    /// 热路径使用预分配环形数组，单帧零堆分配（不产生 GC 垃圾）。
    /// </summary>
    public sealed class SmartTempEngine
    {
        private const int Cap = 512;

        public PurifierState State = PurifierState.Cool;

        public double HotSeconds { get { return _guardSec; } }
        public double UpSeconds { get { return _upSec; } }
        public double DownSeconds { get { return _downSec; } }
        public double LastSlopeCPerMin { get; private set; }       // 趋势斜率（默认 30s 窗口）
        public double LastFastSlopeCPerMin { get; private set; }   // 快速斜率（默认 12s 窗口）
        public double LastPredictedC { get; private set; }
        public double LastSignalC { get; private set; }

        private double _upSec;
        private double _downSec;
        private double _guardSec;
        private double _loadSec;
        private bool _loadBoostOn;
        private int _upTarget; // 0=无, 1=轻档, 2=强档
        private double _lastUpAtSec = -1000000;
        private double _gameCooldownUntilSec = -1000000;

        // 预分配环形缓冲：时间、原始慢中值、滤波信号
        private readonly double[] _time = new double[Cap];
        private readonly double[] _raw = new double[Cap];
        private readonly double[] _sig = new double[Cap];
        private readonly double[] _sort = new double[Cap];
        private int _next;
        private int _count;

        public void Reset()
        {
            _upSec = 0;
            _downSec = 0;
            _guardSec = 0;
            _loadSec = 0;
            _loadBoostOn = false;
            _upTarget = 0;
            _lastUpAtSec = -1000000;
            _gameCooldownUntilSec = -1000000;
            ClearBuffers();
            LastSlopeCPerMin = 0;
            LastFastSlopeCPerMin = 0;
            LastPredictedC = 0;
            LastSignalC = 0;
        }

        public void ClearHistory()
        {
            ClearBuffers();
            LastSlopeCPerMin = 0;
            LastFastSlopeCPerMin = 0;
        }

        private void ClearBuffers()
        {
            _next = 0;
            _count = 0;
        }

        private static string F1(double v)
        {
            return v.ToString("N1", CultureInfo.InvariantCulture);
        }

        private static string SlopeText(double v)
        {
            return (v >= 0 ? "+" : "") + v.ToString("N1", CultureInfo.InvariantCulture) + "°C/分";
        }

        private static PolicyDecision Wrap(PurifierState st, string reason, bool forceNow)
        {
            return new PolicyDecision
            {
                State = st, Source = "temp", Reason = reason, ForceNow = forceNow
            };
        }

        private void Transition(PurifierState next, double nowSec)
        {
            // 只有升档才刷新「升档后最短驻留」计时；降档连锁回落不被额外驻留拖慢
            if ((int)next > (int)State) _lastUpAtSec = nowSec;
            State = next;
            _upSec = 0;
            _downSec = 0;
            _upTarget = 0;
        }

        // 基于最小二乘的斜率（°C/分钟），x 为相对当前时间的负秒数；den 需对应 x 方差 > 1s²
        private static double OlsSlope(int n, double sx, double sy, double sxx, double sxy)
        {
            if (n < 4) return 0;
            double den = n * sxx - sx * sx;
            if (den <= n * 1.0) return 0;
            return (n * sxy - sx * sy) / den * 60.0;
        }

        private static double ClampSlope(double v)
        {
            if (v > 25) return 25;
            if (v < -15) return -15;
            return v;
        }

        // 抗毛刺计时衰减：leakRate<=0 表示关闭渗漏（回到硬清零）；>0 时按速率回落而非一次清零
        private static double DecayVal(double v, double dt, double leakRate)
        {
            if (leakRate <= 0) return 0;
            return Math.Max(0, v - dt * leakRate);
        }

        public PolicyDecision Decide(AppConfig cfg, double nowSec, double dt, TempInput inp)
        {
            if (dt < 0.05 || dt > 120) dt = 1.0;

            int stages = cfg.GetInt("control.stStages", 3) >= 3 ? 3 : 2;
            double lookAheadSec = cfg.GetNum("control.stLookAheadSec", 12);
            double slopeWindowSec = cfg.GetNum("control.stSlopeWindowSec", 30);
            if (slopeWindowSec < 5) slopeWindowSec = 5;
            double fastWinSec = cfg.GetNum("control.stFastSlopeWindowSec", 12);
            if (fastWinSec < 5) fastWinSec = 5;
            double smoothWindowSec = cfg.GetNum("control.stSmoothWindowSec", 12);
            if (smoothWindowSec < 3) smoothWindowSec = 3;
            double maxPredUp = cfg.GetNum("control.stMaxPredictUpC", 3.0);
            double maxPredDown = cfg.GetNum("control.stMaxPredictDownC", -3.0);
            double leakRate = cfg.GetNum("control.stConfirmLeakRate", 1.5);
            if (leakRate < 0) leakRate = 0;

            double lowOnC = cfg.GetNum("control.stLowOnC", 66);
            double lowOffC = cfg.GetNum("control.stLowOffC", 62);
            double highOnC = cfg.GetNum("control.stHighOnC", 72);
            double highOffC = cfg.GetNum("control.stHighOffC", 67);

            double lowConfirmSec = cfg.GetNum("control.stLowConfirmSec", 6);
            double highConfirmSec = cfg.GetNum("control.stHighConfirmSec", 5);
            double lowOffSec = cfg.GetNum("control.stLowOffSec", 15);
            double highOffSec = cfg.GetNum("control.stHighOffSec", 12);
            double fastRiseCPerMin = cfg.GetNum("control.stFastRiseCPerMin", 8);
            double fastConfirmSec = cfg.GetNum("control.stFastConfirmSec", 3);

            double guardC = cfg.GetNum("control.stGuardC", 79);
            double guardSec = cfg.GetNum("control.stGuardSec", 2);
            double criticalC = cfg.GetNum("control.stCriticalC", 84);
            double minUpHoldSec = cfg.GetNum("control.stMinUpHoldSec", 30);

            double loadHighPct = cfg.GetNum("control.stLoadHighPct", 85);
            double loadConfirmSec = cfg.GetNum("control.stLoadConfirmSec", 5);
            double loadBoostHotC = cfg.GetNum("control.stLoadBoostHotC", 66);
            double loadReleaseSec = cfg.GetNum("control.stLoadReleaseSec", 20);
            if (loadReleaseSec < 1) loadReleaseSec = 1;
            int gameCooldown = cfg.GetInt("control.gameCooldownSec", 10);

            // 游戏锁（含退出后冷却秒数）：最高业务优先级，立即强档并清空调节计时
            bool gameHot = false;
            if (!string.IsNullOrEmpty(inp.GameName))
            {
                _gameCooldownUntilSec = nowSec + gameCooldown;
                gameHot = true;
            }
            else if (nowSec < _gameCooldownUntilSec)
            {
                gameHot = true;
            }

            double? sigOpt = inp.SlowC ?? inp.CpuRaw ?? inp.GpuC;
            if (!sigOpt.HasValue)
            {
                return Wrap(State, gameHot ? "游戏锁（无温度数据，保持强档）" : "无温度数据", false);
            }
            double rawSig = sigOpt.Value;

            // 1) 写入原始环形缓冲并求滑动窗口中值（插入排序预分配数组，零 GC）
            _time[_next] = nowSec;
            _raw[_next] = rawSig;
            _next = (_next + 1) % Cap;
            if (_count < Cap) _count++;

            int m = 0;
            for (int i = 0; i < _count; i++)
            {
                int idx = (_next - 1 - i + Cap) % Cap;
                if (nowSec - _time[idx] > smoothWindowSec + 1e-6) break;
                _sort[m++] = _raw[idx];
            }
            for (int i = 1; i < m; i++)
            {
                double v = _sort[i];
                int j = i - 1;
                while (j >= 0 && _sort[j] > v) { _sort[j + 1] = _sort[j]; j--; }
                _sort[j + 1] = v;
            }
            double signal = m > 0 ? _sort[m / 2] : rawSig;
            int slot = (_next - 1 + Cap) % Cap;
            _sig[slot] = signal;
            LastSignalC = signal;

            if (gameHot)
            {
                _upSec = 0; _downSec = 0; _guardSec = 0; _upTarget = 0;
                LastPredictedC = signal;
                LastSlopeCPerMin = 0;
                LastFastSlopeCPerMin = 0;
                bool wasHot = State == PurifierState.Hot;
                State = PurifierState.Hot;
                return Wrap(State, wasHot ? "游戏锁保持强档" : "游戏锁（立即强档）", true);
            }

            // 2) 单趟遍历同时计算趋势斜率（30s）与快速斜率（12s），零临时对象分配
            double maxW = Math.Max(slopeWindowSec, fastWinSec);
            int nT = 0, nF = 0;
            double sxT = 0, syT = 0, sxxT = 0, sxyT = 0;
            double sxF = 0, syF = 0, sxxF = 0, sxyF = 0;
            for (int i = 0; i < _count; i++)
            {
                int idx = (_next - 1 - i + Cap) % Cap;
                double age = nowSec - _time[idx];
                if (age > maxW) break; // 由新到旧遍历，超窗即可停
                if (age < -0.01) continue;
                double x = -age, y = _sig[idx];
                nT++; sxT += x; syT += y; sxxT += x * x; sxyT += x * y;
                if (age <= fastWinSec)
                {
                    nF++; sxF += x; syF += y; sxxF += x * x; sxyF += x * y;
                }
            }
            double slopeTrend = ClampSlope(OlsSlope(nT, sxT, syT, sxxT, sxyT));
            double slopeFast = ClampSlope(OlsSlope(nF, sxF, syF, sxxF, sxyF));
            LastSlopeCPerMin = slopeTrend;
            LastFastSlopeCPerMin = slopeFast;

            // 外推限制：限制向上/向下预支幅度，避免热区毛刺把预测温度推飞
            double predDelta = slopeTrend * (lookAheadSec / 60.0);
            if (predDelta > maxPredUp) predDelta = maxPredUp;
            if (predDelta < maxPredDown) predDelta = maxPredDown;
            double pred = signal + predDelta;
            LastPredictedC = pred;

            // 极限高温：0 确认、忽略最短驻留与最小切换间隔（ForceNow），立即强档
            if (signal >= criticalC)
            {
                bool changed = State != PurifierState.Hot;
                State = PurifierState.Hot;
                _upSec = 0; _downSec = 0; _guardSec = 0; _upTarget = 0;
                if (changed) _lastUpAtSec = nowSec;
                return Wrap(State, "极限高温保护 " + F1(signal) + "°C→强档", true);
            }

            // 高温保护：guardC 持续 guardSec 秒直接强档（不受升档驻留限制；保护计时保持严格清零）
            if (signal >= guardC)
            {
                _guardSec += dt;
                if (_guardSec >= guardSec)
                {
                    bool changed = State != PurifierState.Hot;
                    State = PurifierState.Hot;
                    _upSec = 0; _downSec = 0; _upTarget = 0;
                    if (changed) _lastUpAtSec = nowSec;
                    return Wrap(State, "高温保护 " + F1(signal) + "°C→强档", false);
                }
            }
            else _guardSec = 0;

            // 3) 负载辅助：锁存 + 释放保持。触发后须连续低负载 loadReleaseSec 秒才撤除负载辅助，
            //    避免游戏/编译负载在 85% 上下抖动时辅助状态反复横跳。
            bool loadHigh = (inp.CpuLoad.HasValue && inp.CpuLoad.Value >= loadHighPct) ||
                            (inp.GpuLoad.HasValue && inp.GpuLoad.Value >= loadHighPct);
            if (loadHigh)
            {
                _loadSec = Math.Min(loadConfirmSec, _loadSec + dt);
                if (_loadSec >= loadConfirmSec - 1e-6) _loadBoostOn = true;
            }
            else
            {
                double loadDecay = _loadBoostOn ? (loadConfirmSec / loadReleaseSec) : leakRate;
                _loadSec = _loadBoostOn ? Math.Max(0, _loadSec - dt * loadDecay) : DecayVal(_loadSec, dt, leakRate);
                if (_loadSec <= 1e-6) { _loadSec = 0; _loadBoostOn = false; }
            }
            bool loadBoost = _loadBoostOn;

            // 负载保持前馈：负载还在发热时，不因风档刚把温度吹低就误判“已经凉下来”而撤档
            double lowHoldLoadPct = cfg.GetNum("control.stLowHoldLoadPct", 30);
            bool lowLoadHold = (inp.CpuLoad.HasValue && inp.CpuLoad.Value >= lowHoldLoadPct) ||
                               (inp.GpuLoad.HasValue && inp.GpuLoad.Value >= lowHoldLoadPct + 5);
            bool loadHot = loadBoost && signal >= loadBoostHotC;
            bool loadLow = loadBoost && !loadHot;

            bool stepUp = !string.Equals(cfg.GetStr("control.stStepUp", "true"), "false", StringComparison.OrdinalIgnoreCase);
            double directHotC = cfg.GetNum("control.stDirectHotC", 77);
            double lowMinHoldSec = cfg.GetNum("control.stLowMinHoldSec", 15);
            bool fastRise = slopeFast >= fastRiseCPerMin || slopeTrend >= fastRiseCPerMin;
            // 外推只用于「提前感知」，不在当前滤波信号已达标时用负向外推否决/拖延升档
            bool wantHighTemp = pred >= highOnC || signal >= highOnC;
            bool wantHigh = wantHighTemp || loadHot;
            double upNeed = (loadHot || fastRise) ? fastConfirmSec : highConfirmSec;
            string upTag = loadHot ? "负载辅助" : (fastRise ? "快速升温" : "预测升温");

            if (stages < 3 && State == PurifierState.Low) State = PurifierState.Hot;

            bool holdOk = (nowSec - _lastUpAtSec) >= minUpHoldSec;

            if (State == PurifierState.Cool)
            {
                _downSec = 0;
                // 逐级升档：普通升温先开轻档压温，仅高温（signal≥directHotC）或关闭 stStepUp 时直跳强档
                bool goDirectHot = wantHigh && (!stepUp || stages < 3 || signal >= directHotC);
                bool wantLow = stages >= 3 && (pred >= lowOnC || signal >= lowOnC || loadBoost);
                int target = goDirectHot ? 2 : (wantLow ? 1 : 0);

                if (target == 0)
                {
                    _upTarget = 0;
                    _upSec = DecayVal(_upSec, dt, leakRate);
                    return Wrap(State, "温度舒适，保持睡眠（慢中值 " + F1(signal) + "°C）", false);
                }

                double need = target == 2 ? upNeed : lowConfirmSec;
                if (_upTarget != 0 && _upTarget != target)
                    _upSec = Math.Min(_upSec * 0.5, need * 0.5); // 换目标最多继承一半进度
                _upTarget = target;
                _upSec = Math.Min(60, _upSec + dt);
                if (_upSec >= need)
                {
                    PurifierState to = target == 2 ? PurifierState.Hot : PurifierState.Low;
                    Transition(to, nowSec);
                    string why = target == 2 ? upTag : (loadBoost && pred < lowOnC ? "负载辅助" : "预测升温");
                    return Wrap(State, why + "（慢中值 " + F1(signal) + "°C / 预测 " + F1(pred) + "°C）→" +
                        (target == 2 ? "强档" : "轻档"), false);
                }
                return Wrap(State, target == 2 ? (upTag + "确认中（预测 " + F1(pred) + "°C）")
                                              : ("轻档确认中（预测 " + F1(pred) + "°C）"), false);
            }

            if (State == PurifierState.Low)
            {
                if (wantHigh && (nowSec - _lastUpAtSec) >= lowMinHoldSec)
                {
                    _upSec = Math.Min(60, _upSec + dt);
                    if (_upSec >= upNeed)
                    {
                        Transition(PurifierState.Hot, nowSec);
                        return Wrap(State, upTag + "（慢中值 " + F1(signal) + "°C / 预测 " + F1(pred) + "°C）→强档", false);
                    }
                }
                else _upSec = DecayVal(_upSec, dt, leakRate);

                // 温度明显低于回差线（深冷）时不受负载保持限制；否则有持续负载时不轻易撤档
                bool deepCool = signal <= lowOffC - 4.0;
                bool coolOk = !lowLoadHold || deepCool;
                coolOk = coolOk && ((signal <= lowOffC - 2.5) ||
                                    (signal <= lowOffC && slopeTrend <= 1.5));
                _downSec = coolOk ? Math.Min(60, _downSec + dt) : DecayVal(_downSec, dt, leakRate);
                if (_downSec >= lowOffSec && holdOk)
                {
                    Transition(PurifierState.Cool, nowSec);
                    return Wrap(State, "温度稳定回落（慢中值 " + F1(signal) + "°C，斜率 " + SlopeText(slopeTrend) + "）→睡眠", false);
                }
                return Wrap(State, "保持轻档（慢中值 " + F1(signal) + "°C / 预测 " + F1(pred) + "°C）", false);
            }

            // Hot：重载仍在持续时，回轻档需要更低一点的温度（减少风扇热惯性引起的半拍假回落）
            _upSec = 0;
            double hotOffNeed = highOffSec;
            double hotHoldLoadPct = cfg.GetNum("control.stHighHoldLoadPct", 45);
            bool heavyHold = (inp.CpuLoad.HasValue && inp.CpuLoad.Value >= hotHoldLoadPct) ||
                             (inp.GpuLoad.HasValue && inp.GpuLoad.Value >= 60);
            double hotThreshold = heavyHold ? (highOffC - 2.0) : highOffC;
            bool hotCoolOk = (signal <= hotThreshold - 2.5) ||
                             (signal <= hotThreshold && slopeTrend <= 1.5);
            _downSec = hotCoolOk ? Math.Min(60, _downSec + dt) : DecayVal(_downSec, dt, leakRate);
            if (_downSec >= hotOffNeed && holdOk)
            {
                // 已经很凉（低于轻档退出线）直接回睡眠，避免 4档→2档→睡眠 的冗余二次切换
                PurifierState next = (stages >= 3 && signal > lowOffC) ? PurifierState.Low : PurifierState.Cool;
                Transition(next, nowSec);
                return Wrap(State, "温度回落（慢中值 " + F1(signal) + "°C）→" + (next == PurifierState.Low ? "轻档" : "睡眠"), false);
            }
            return Wrap(State, "保持强档（慢中值 " + F1(signal) + "°C / 预测 " + F1(pred) + "°C）", false);
        }
    }
}
