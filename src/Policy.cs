using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace MiPurifierNext
{
    public enum PurifierState { Cool, Low, Hot }

    public sealed class PolicyDecision
    {
        public PurifierState State;
        public string Source;
        public string Reason;
        public bool ForceNow;   // 极限保护 / 游戏锁等场景可绕过最小切换间隔立即下发
    }

    public sealed class GameDetector
    {
        private readonly object _gate = new object();
        private readonly List<GameRule> _rules = new List<GameRule>();
        private readonly List<string> _running = new List<string>();
        private double _lastCheckMono = -1;
        private int _cacheSec = 10;
        private bool _active;
        private string _name;
        private GameRule _activeRule;

        public bool Active { get { lock (_gate) return _active; } }
        public string Name { get { lock (_gate) return _name; } }
        public GameRule ActiveRule { get { lock (_gate) return _activeRule == null ? null : _activeRule.Clone(); } }
        public string[] RunningProcesses { get { lock (_gate) return _running.ToArray(); } }

        public void Configure(AppConfig cfg)
        {
            lock (_gate)
            {
                _rules.Clear();
                List<GameRule> loaded = GameRuleCodec.Load(cfg);
                for (int i = 0; i < loaded.Count; i++) _rules.Add(loaded[i]);
                _cacheSec = cfg.GetInt("games.checkIntervalSec", 10);
                if (_cacheSec < 1) _cacheSec = 10;
                _lastCheckMono = -1;
                _active = false;
                _name = null;
                _activeRule = null;
                _running.Clear();
            }
        }

        public string Check()
        {
            lock (_gate)
            {
                if (_rules.Count == 0)
                {
                    _active = false;
                    _name = null;
                    _activeRule = null;
                    _running.Clear();
                    return null;
                }
                double mono = PolicyEngine.MonotonicSec();
                if (_lastCheckMono >= 0 && (mono - _lastCheckMono) < _cacheSec)
                    return _active ? _name : null;
                _lastCheckMono = mono;

                HashSet<string> running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Process[] procs = null;
                try
                {
                    procs = Process.GetProcesses();
                    for (int i = 0; i < procs.Length; i++)
                    {
                        try { if (!string.IsNullOrEmpty(procs[i].ProcessName)) running.Add(procs[i].ProcessName); }
                        catch { }
                    }
                }
                finally
                {
                    if (procs != null)
                    {
                        for (int i = 0; i < procs.Length; i++)
                        {
                            try { procs[i].Dispose(); } catch { }
                        }
                    }
                }

                _running.Clear();
                GameRule hit = null;
                for (int i = 0; i < _rules.Count; i++)
                {
                    GameRule rule = _rules[i];
                    if (rule == null || !rule.Enabled) continue;
                    string bare = GameRuleCodec.StripExe(rule.ProcessName);
                    if (bare.Length == 0 || !running.Contains(bare)) continue;
                    _running.Add(rule.ProcessName);
                    if (hit == null) hit = rule;
                }
                _active = hit != null;
                _activeRule = hit == null ? null : hit.Clone();
                _name = _activeRule == null ? null : _activeRule.ProcessName;
                return _name;
            }
        }
    }
    public sealed class PolicyEngine
    {
        private struct Sample { public DateTime T; public double V; }
        private readonly List<Sample> _tempHistory = new List<Sample>();

        public PurifierState State = PurifierState.Cool;
        public double HotSeconds;
        public double CoolSeconds;
        public double FanUpSeconds;
        public double FanDownSeconds;
        public DateTime LastDecisionAt = DateTime.MinValue;
        public DateTime GameCooldownUntil = DateTime.MinValue;

        private readonly SmartTempEngine _smart = new SmartTempEngine();
        public SmartTempEngine Smart { get { return _smart; } }
        private readonly TwoStateTempEngine _two = new TwoStateTempEngine();
        public TwoStateTempEngine Two { get { return _two; } }
        private double _lastSmartSec = -1;

        public static double MonotonicSec()
        {
            return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        }

        public void ResetTimers()
        {
            HotSeconds = 0; CoolSeconds = 0;
            FanUpSeconds = 0; FanDownSeconds = 0;
            LastDecisionAt = DateTime.MinValue;
            _lastSmartSec = -1;
            _lastTwoSec = -1;
            _smart.Reset();
            _two.ResetTimers();
        }

        public void ResetHistory()
        {
            _tempHistory.Clear();
            _smart.ClearHistory();
            _two.ClearHistory();
        }

        private double _lastTwoSec = -1;

        /// <summary>经典两态温控（temp2）：核心对齐原版 Get-DesiredStateByTemp，只输出睡眠/强档。</summary>
        public PolicyDecision DecideTwoState(AppConfig cfg, double? slowC, double? cpuRaw,
            double? cpuLoad, double? gpuLoad, string gameName)
        {
            if (!string.IsNullOrEmpty(gameName))
                GameCooldownUntil = DateTime.Now.AddSeconds(cfg.GetInt("control.gameCooldownSec", 10));
            double nowSec = MonotonicSec();
            double interval = cfg.GetNum("control.sampleIntervalSec", 1);
            if (interval <= 0) interval = 1.0;
            double dt = _lastTwoSec < 0 ? interval : (nowSec - _lastTwoSec);
            _lastTwoSec = nowSec;
            PolicyDecision d = _two.Decide(cfg, dt, slowC, cpuRaw, cpuLoad, gpuLoad, gameName);
            this.State = d.State;
            return d;
        }

        /// <summary>优化版智能温控：趋势外推 + 三档/两档可选 + 负载软辅助 + 两级高温保护。</summary>
        public PolicyDecision DecideSmartTemp(AppConfig cfg, double? slowC, double? cpuRaw, double? gpuC,
            double? cpuLoad, double? gpuLoad, string gameName)
        {
            if (!string.IsNullOrEmpty(gameName))
                GameCooldownUntil = DateTime.Now.AddSeconds(cfg.GetInt("control.gameCooldownSec", 10));
            double nowSec = MonotonicSec();
            double interval = cfg.GetNum("control.sampleIntervalSec", 1);
            double dt = _lastSmartSec < 0 ? interval : (nowSec - _lastSmartSec);
            _lastSmartSec = nowSec;
            _smart.State = this.State;
            TempInput inp = new TempInput
            {
                SlowC = slowC, CpuRaw = cpuRaw, GpuC = gpuC,
                CpuLoad = cpuLoad, GpuLoad = gpuLoad, GameName = gameName
            };
            PolicyDecision d = _smart.Decide(cfg, nowSec, dt, inp);
            this.State = d.State;
            return d;
        }

        public void AddTempSample(double slowC)
        {
            DateTime now = DateTime.Now;
            _tempHistory.Add(new Sample { T = now, V = slowC });
            while (_tempHistory.Count > 0 && (now - _tempHistory[0].T).TotalSeconds > 180)
                _tempHistory.RemoveAt(0);
        }

        private double GetDeltaSeconds(double interval)
        {
            DateTime now = DateTime.Now;
            double dt = interval;
            if (LastDecisionAt != DateTime.MinValue) dt = (now - LastDecisionAt).TotalSeconds;
            if (dt <= 0 || dt > 120) dt = interval;
            LastDecisionAt = now;
            return dt;
        }

        /// <summary>温度两态策略，判定规则与 v1.5.10 对齐。</summary>
        public PolicyDecision DecideTemp(AppConfig cfg, double? slowRaw, double? rawC,
            double? cpuLoad, double? gpuUtil, string gameName)
        {
            double onC = cfg.GetNum("control.tempOnC", 68);
            double offC = cfg.GetNum("control.tempOffC", 64);
            double riseC = cfg.GetNum("control.tempRiseC", 4);
            int riseWin = cfg.GetInt("control.tempRiseWindowSec", 120);
            double highC = cfg.GetNum("control.tempHighC", 81);
            int confirm = cfg.GetInt("control.tempConfirmSec", 8);
            int coolSec = cfg.GetInt("control.tempCoolSec", 12);
            double dropC = cfg.GetNum("control.tempCoolDropC", 5);
            int gameCooldown = cfg.GetInt("control.gameCooldownSec", 10);
            double loadUp = cfg.GetNum("control.cpuLoadUpPct", 85);
            double gpuUp = cfg.GetNum("control.gpuUtilUpPct", 85);
            double rawFloor = cfg.GetNum("control.tempRawFloorC", 68);
            double interval = cfg.GetNum("control.sampleIntervalSec", 1);

            if (!slowRaw.HasValue)
                return new PolicyDecision { State = State, Source = "temp", Reason = "无温度数据" };
            double slow = slowRaw.Value;
            DateTime now = DateTime.Now;
            double dt = GetDeltaSeconds(interval);

            double baseVal = slow, peak = slow;
            for (int i = 0; i < _tempHistory.Count; i++)
            {
                double age = (now - _tempHistory[i].T).TotalSeconds;
                if (age < 0 || age > riseWin) continue;
                if (_tempHistory[i].V < baseVal) baseVal = _tempHistory[i].V;
                if (_tempHistory[i].V > peak) peak = _tempHistory[i].V;
            }
            double rise = slow - baseVal;
            double drop = peak - slow;

            bool gameHot = false;
            if (!string.IsNullOrEmpty(gameName))
            {
                GameCooldownUntil = now.AddSeconds(gameCooldown);
                gameHot = true;
            }
            else if (GameCooldownUntil != DateTime.MinValue && now < GameCooldownUntil)
            {
                gameHot = true;
            }

            // 修复旧版 BUG：temp 下游戏锁原先被 !gameHot 挡住永远进不了强档；现在立即强档
            if (gameHot)
            {
                HotSeconds = 0; CoolSeconds = 0;
                State = PurifierState.Hot;
                return new PolicyDecision { State = State, Source = "temp", Reason = "游戏锁", ForceNow = true };
            }

            bool loadHigh = (cpuLoad.HasValue && cpuLoad.Value >= loadUp) ||
                            (gpuUtil.HasValue && gpuUtil.Value >= gpuUp);
            bool rawOk = !rawC.HasValue || rawC.Value >= rawFloor;
            // 绝对高温兜底不受 rawFloor 限制（GPU 热而 CPU 冷时仍应保护）
            bool hotNow = loadHigh || (slow >= highC) ||
                          (rawOk && slow >= onC && rise >= riseC);
            bool coolNow = slow <= offC || drop >= dropC;

            if (hotNow) HotSeconds += dt; else HotSeconds = 0;
            if (coolNow) CoolSeconds += dt; else CoolSeconds = 0;

            if (State == PurifierState.Hot)
            {
                int needCool = (drop >= dropC && slow < onC) ? 3 : coolSec;
                if (CoolSeconds >= needCool)
                {
                    State = PurifierState.Cool;
                    return new PolicyDecision { State = State, Source = "temp", Reason = "温度回落" };
                }
                return new PolicyDecision { State = State, Source = "temp", Reason = "保持强档" };
            }
            int needHot = (slow >= highC) ? 3 : confirm;
            if (HotSeconds >= needHot)
            {
                State = PurifierState.Hot;
                return new PolicyDecision { State = State, Source = "temp", Reason = "温度升高" };
            }
            return new PolicyDecision { State = State, Source = "temp", Reason = "保持睡眠" };
        }

        /// <summary>风扇占空比三档策略（睡眠 / 轻档 2 / 强档 4）。</summary>
        public PolicyDecision DecideFan(AppConfig cfg, int duty, double? slowC, string gameName)
        {
            double lowOn = cfg.GetNum("control.fanLowOnDuty", 34);
            double highOn = cfg.GetNum("control.fanHighOnDuty", 45);
            double highOff = cfg.GetNum("control.fanHighOffDuty", 40);
            double lowOff = cfg.GetNum("control.fanLowOffDuty", 31);
            int upSec = cfg.GetInt("control.fanConfirmSec", 4);
            int coolSec = cfg.GetInt("control.fanCoolSec", 6);
            int sleepSec = cfg.GetInt("control.fanSleepSec", 12);
            double guardC = cfg.GetNum("control.fanTempGuardC", 81);
            int gameCooldown = cfg.GetInt("control.gameCooldownSec", 10);
            double interval = cfg.GetNum("control.sampleIntervalSec", 1);

            double dt = GetDeltaSeconds(interval);
            DateTime now = DateTime.Now;
            bool gameHot = false;
            if (!string.IsNullOrEmpty(gameName))
            {
                GameCooldownUntil = now.AddSeconds(gameCooldown);
                gameHot = true;
            }
            else if (GameCooldownUntil != DateTime.MinValue && now < GameCooldownUntil)
            {
                gameHot = true;
            }
            bool tempGuard = slowC.HasValue && slowC.Value >= guardC;

            if (gameHot || tempGuard)
            {
                FanUpSeconds = 0; FanDownSeconds = 0;
                State = PurifierState.Hot;
                return new PolicyDecision
                {
                    State = State, Source = "fan",
                    Reason = gameHot ? "游戏锁" : "温度兜底"
                };
            }

            if (State == PurifierState.Cool)
            {
                FanDownSeconds = 0;
                if (duty >= lowOn) FanUpSeconds += dt; else FanUpSeconds = 0;
                if (FanUpSeconds >= upSec)
                {
                    State = PurifierState.Low;
                    return new PolicyDecision { State = State, Source = "fan", Reason = "Duty 升轻档" };
                }
            }
            else if (State == PurifierState.Low)
            {
                if (duty >= highOn) { FanUpSeconds += dt; FanDownSeconds = 0; }
                else if (duty <= lowOff) { FanDownSeconds += dt; FanUpSeconds = 0; }
                else { FanUpSeconds = 0; FanDownSeconds = 0; }

                if (FanUpSeconds >= upSec)
                {
                    State = PurifierState.Hot;
                    return new PolicyDecision { State = State, Source = "fan", Reason = "Duty 升强档" };
                }
                if (FanDownSeconds >= sleepSec)
                {
                    State = PurifierState.Cool;
                    return new PolicyDecision { State = State, Source = "fan", Reason = "Duty 回睡眠" };
                }
            }
            else
            {
                FanUpSeconds = 0;
                if (duty <= highOff) FanDownSeconds += dt; else FanDownSeconds = 0;
                if (FanDownSeconds >= coolSec)
                {
                    State = PurifierState.Low;
                    return new PolicyDecision { State = State, Source = "fan", Reason = "Duty 回轻档" };
                }
            }
            return new PolicyDecision { State = State, Source = "fan", Reason = "保持" };
        }
    }
}
