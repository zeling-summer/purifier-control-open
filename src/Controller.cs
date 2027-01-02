using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;

namespace MiPurifierNext
{
    public sealed class ControllerSnapshot
    {
        public bool Online;
        public bool HasConnection;
        public bool DryRun;
        public string ActiveStrategy;
        public bool GameActive;
        public bool IsPaused;
        public bool IsBoosting;
        public bool ManualOverride;
        public bool ManualPending;
        public int ManualTargetKind;
        public bool ManualTargetPowerOn;
        public string ManualTargetMode;
        public int ManualTargetFavoriteLevel;
        public PurifierState State;
        public string GameName;
        public string DecisionSource;
        public string LastDecisionReason;
        public double? CpuTemp;
        public double? GpuTemp;
        public double? SlowTemp;
        public double? CpuLoad;
        public double? GpuLoad;
        public DateTime HoldUntil;
        public DateTime BoostUntil;
        public string[] RunningGames;
        public Dictionary<string, object> LastStatus;
        public double StatusAgeSeconds = -1;
        public TempSnapshot LastSnapshot;
        public long TempHistorySeq;
        public int ApplyCount;
    }

    public sealed class Controller
    {
        private const double NoDeadline = PolicyEngine.NoDeadline;
        private static double NowSec() { return PolicyEngine.MonotonicSec(); }

        private static readonly string[] StatusProps = new string[]
        {
            "power", "mode", "favorite_level", "temp_dec", "humidity",
            "aqi", "motor1_speed", "filter1_life", "f1_hour"
        };

        private readonly object _gate = new object();
        private readonly AppConfig _cfg;
        private DeviceConnection _connection;
        private readonly CredentialStore _credentials;
        private bool _persistConnection = true;
        private readonly Func<long, int, string> _findOnLan;
        internal Func<string, string, int, MiIoClient> DeviceClientFactory =
            delegate(string ip, string token, int timeoutMs) { return new MiIoClient(ip, token, timeoutMs); };
        private readonly PolicyEngine _policy = new PolicyEngine();
        private readonly GameDetector _games = new GameDetector();
        private MiIoClient _device;
        private sealed class ControlLoop
        {
            public volatile bool Stop;
            public Thread Thread;
        }

        private ControlLoop _loop;
        private bool _restartPending;
        internal int StopJoinTimeoutMs = 5000;
        private double _lastStatusMono = NoDeadline;
        private double _lastApplyAt = NoDeadline;
        private double _lastConnectAttempt = NoDeadline;
        private double _lastDiscoverAt = NoDeadline;
        private double _lastOfflineLogAt = NoDeadline;
        private double _lastNoTempWarnAt = NoDeadline;
        private double _lastTsRefresh = NoDeadline;
        private double _startedAt = NowSec();
        private bool _hasInitialState;
        private int _failStreak;
        private double _offlineSince = NoDeadline;
        private string _gameLogged;
        private int _lastGameLevel = -1;
        private string _strategy = "temp2";
        private int _customLevel = -1;
        private double _lastDebugStatusAt = NoDeadline;
        private string _lastAppliedDeviceState;
        private int _lastAppliedHotLevel = -1;
        private double _lastShadowLogAt = NoDeadline;
        private PurifierState _lastShadowState = PurifierState.Cool;
        private bool _pendingPause;
        private bool _pendingResume;
        private bool _pendingBoost;
        private bool _pendingCancelBoost;
        private bool _pendingReconnect;
        private bool _pendingPolicyReset;
        private int _pendingPauseMinutes;
        private int _pendingBoostMinutes;
        private bool _manualOverride;
        private int _pendingManualKind;
        private int _pendingManualVersion;
        private bool _pendingManualPowerOn;
        private string _pendingManualMode;
        private int _pendingManualFavoriteLevel;
        private int _manualTargetKind;
        private bool _manualTargetPowerOn;
        private string _manualTargetMode;
        private int _manualTargetFavoriteLevel;
        private bool _manualConfirmPending;
        private double _manualConfirmSince = NoDeadline;
        private double _lastManualAttemptAt = NoDeadline;
        private double _lastManualErrorAt = NoDeadline;
        private int _commandVersion;

        public volatile bool DryRun;
        public bool Online;
        public PurifierState State = PurifierState.Cool;
        public string DecisionSource = "temp";
        public string LastDecisionReason = "";

        public string ActiveStrategy { get { return _strategy; } }
        public double? CpuTemp;
        public double? GpuTemp;
        public double? SlowTemp;
        public double? CpuLoad;
        public double? GpuLoad;
        public string GameName;
        public bool GameActive;
        public double HoldUntil = NoDeadline;
        public double BoostUntil = NoDeadline;
        public bool IsBoosting { get { lock (_gate) return NowSec() < BoostUntil; } }
        public bool IsPaused { get { lock (_gate) return NowSec() < HoldUntil; } }
        public double ManualSuppressUntil = NoDeadline;
        public long TempHistorySeq { get; private set; }
        private readonly double[] _tempRing = new double[120];
        private int _tempRingNext;
        private int _tempRingCount;
        private bool _justEndedBoost;
        public Dictionary<string, object> LastStatus;
        public TempSnapshot LastSnapshot;
        public int ApplyCount;

        public Controller(AppConfig cfg)
            : this(cfg, null, null)
        {
        }

        public Controller(AppConfig cfg, DeviceConnection connection, CredentialStore credentials)
            : this(cfg, connection, credentials, null)
        {
        }

        internal Controller(AppConfig cfg, DeviceConnection connection, CredentialStore credentials,
            Func<long, int, string> findOnLan)
        {
            _cfg = cfg;
            _connection = connection;
            _credentials = credentials;
            _findOnLan = findOnLan ?? new Func<long, int, string>(MiIoClient.FindOnLan);
            DryRun = cfg.GetBool("control.dryRun", false);
            _manualOverride = cfg.GetBool("control.manualOverride", false);
            _strategy = NormalizeStrategy(cfg.GetStr("control.strategy", "temp2"));
            _games.Configure(cfg);
        }

        public DeviceConnection Connection { get { return _connection; } }
        public bool PersistConnection
        {
            get { return _persistConnection; }
            set { _persistConnection = value; }
        }

        public void SetConnection(DeviceConnection connection)
        {
            SetConnection(connection, true);
        }

        internal void SetConnection(DeviceConnection connection, bool restart)
        {
            StopSilent();
            _connection = connection;
            lock (_gate)
            {
                Online = false;
                _lastConnectAttempt = NoDeadline;
                _lastDiscoverAt = NoDeadline;
                _offlineSince = NoDeadline;
                _failStreak = 0;
                if (connection == null) _restartPending = false;
            }
            SessionWatch.UpdateEndpoint(connection == null ? "" : connection.Address,
                connection == null ? "" : connection.Token,
                _cfg.GetBool("lifecycle.powerOffAtShutdown", true),
                connection == null ? 0 : connection.DeviceId,
                connection == null ? "" : connection.Model);
            if (restart && connection != null) Start();
        }

        internal static bool IsExpectedDevice(DeviceConnection connection, long connectedDeviceId)
        {
            if (connection == null || connectedDeviceId <= 0) return false;
            return connection.DeviceId <= 0 || connection.DeviceId == connectedDeviceId;
        }
        private static string NormalizeStrategy(string value)
        {
            string strategy = (value ?? "temp2").Trim().ToLowerInvariant();
            // 风扇桥接（fan）已移除：旧配置回退到默认两态温控。
            if (strategy == "fan") return "temp2";
            return strategy;
        }

        public string ReloadConfig()
        {
            _games.Configure(_cfg);
            DryRun = _cfg.GetBool("control.dryRun", false);
            AppLog.SetKeepDays(_cfg.GetInt("logging.keepDays", 14));
            SessionWatch.UpdateEndpoint(_connection == null ? "" : _connection.Address,
                _connection == null ? "" : _connection.Token,
                _cfg.GetBool("lifecycle.powerOffAtShutdown", true),
                _connection == null ? 0 : _connection.DeviceId,
                _connection == null ? "" : _connection.Model);
            string configured = NormalizeStrategy(_cfg.GetStr("control.strategy", "temp2"));
            if (!string.Equals(configured, _strategy, StringComparison.Ordinal))
                return "温控策略已变更，重启程序后生效";
            return null;
        }

        public void Start()
        {
            lock (_gate)
            {
                if (_loop != null)
                {
                    // 旧循环还在退出：不叠新线程，等它结束后由 ResumePendingStart 启动挂起的重启。
                    if (_loop.Stop) _restartPending = true;
                    return;
                }
                StartLoopLocked();
            }
        }

        // 由现有 1 秒 UI 定时器调用：停线程超时后，确认旧循环已退出再启动挂起的重启。
        public void ResumePendingStart()
        {
            lock (_gate)
            {
                if (_loop != null || !_restartPending) return;
                _restartPending = false;
                if (_connection != null) StartLoopLocked();
            }
        }

        private void StartLoopLocked()
        {
            ControlLoop loop = new ControlLoop();
            loop.Thread = new Thread(delegate() { Run(loop); });
            loop.Thread.IsBackground = true;
            loop.Thread.Name = "ControlLoop";
            _loop = loop;
            loop.Thread.Start();
        }

        public void Stop()
        {
            StopCore();
        }

        public void StopSilent()
        {
            StopCore();
        }

        private void StopCore()
        {
            ControlLoop loop;
            lock (_gate)
            {
                loop = _loop;
                if (loop != null) loop.Stop = true;
                Monitor.PulseAll(_gate);
            }
            if (loop != null)
            {
                Thread t = loop.Thread;
                if (t == null || t == Thread.CurrentThread) return;
                bool exited = false;
                try { exited = t.Join(StopJoinTimeoutMs); } catch { exited = true; }
                if (!exited) return; // 旧线程还在忙：_device 由它的退出路径清理，等 ResumePendingStart 再重启
            }
            lock (_gate)
            {
                if (_device != null) { _device.Close(); _device = null; }
                Online = false;
            }
        }

        private bool StopRequested
        {
            get
            {
                ControlLoop loop = _loop;
                return SessionWatch.SessionEnding || (loop != null && loop.Stop);
            }
        }

        public void PauseMinutes(int minutes)
        {
            if (minutes < 1) minutes = 1;
            lock (_gate)
            {
                _pendingPause = true;
                _pendingPauseMinutes = minutes;
                _pendingResume = false;
                _pendingBoost = false;
                _pendingCancelBoost = false;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            AppLog.Info("已请求暂停自动控制 " + minutes + " 分钟");
        }

        public void TogglePause()
        {
            bool wasPaused;
            lock (_gate)
            {
                wasPaused = _pendingResume ? false :
                    (_pendingPause || NowSec() < HoldUntil);
            }
            if (wasPaused) ResumeControl();
            else PauseMinutes(30);
        }

        public void ResumeControl()
        {
            lock (_gate)
            {
                _pendingResume = true;
                _pendingPause = false;
                _pendingBoost = false;
                _pendingCancelBoost = false;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            AppLog.Info("已请求恢复自动控制");
        }

        public void BoostMinutes(int minutes)
        {
            if (minutes < 1) minutes = 1;
            lock (_gate)
            {
                _pendingBoost = true;
                _pendingBoostMinutes = minutes;
                _pendingPause = false;
                _pendingResume = false;
                _pendingCancelBoost = false;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            AppLog.Info("已请求开启强风助推 " + minutes + " 分钟（期间保持最大风量档）");
        }

        public void CancelBoost()
        {
            lock (_gate)
            {
                bool effectiveBoost = _pendingBoost || NowSec() < BoostUntil;
                if (!effectiveBoost) return;
                _pendingBoost = false;
                _pendingCancelBoost = true;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            AppLog.Info("已请求取消强风助推，交还智能温控");
        }

        public void Reconnect()
        {
            lock (_gate)
            {
                _pendingReconnect = true;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            AppLog.Info("已请求手动重连");
        }

        public void ManualSetPower(bool on)
        {
            QueueManualCommand(on ? 1 : 2, on, null, -1, on ? "手动开启净化器" : "手动关闭净化器");
        }

        public void ManualSetMode(string mode)
        {
            string m = (mode ?? "").Trim().ToLowerInvariant();
            if (m != "auto" && m != "silent" && m != "favorite") return;
            QueueManualCommand(3, false, m, -1, "手动切换净化器模式：" + m);
        }

        public void ManualSetFavoriteLevel(int level)
        {
            if (level < 0) level = 0;
            if (level > 17) level = 17;
            level = ClampFavoriteLevel(level);
            QueueManualCommand(4, false, "favorite", level, "手动设置最爱档位：" + level);
        }

        public void ResumeAutomaticControl()
        {
            bool changed;
            lock (_gate)
            {
                changed = _manualOverride || _pendingManualKind != 0;
                _manualOverride = false;
                _pendingManualKind = 0;
                _pendingManualVersion++;
                _manualTargetKind = 0; _manualTargetMode = null; _manualTargetFavoriteLevel = -1;
                _manualConfirmPending = false; _manualConfirmSince = NoDeadline;
                HoldUntil = NoDeadline;
                BoostUntil = NoDeadline;
                _hasInitialState = false;
                _lastAppliedDeviceState = null; _lastAppliedHotLevel = -1;
                _lastApplyAt = NoDeadline;
                ManualSuppressUntil = NowSec() + 30;
                _pendingPolicyReset = true;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            if (changed)
            {
                PersistManualOverride(false);
                AppLog.Info("已请求恢复程序自动温控");
            }
        }

        private void QueueManualCommand(int kind, bool powerOn, string mode, int level, string logText)
        {
            lock (_gate)
            {
                _manualOverride = true;
                _pendingManualKind = kind;
                _pendingManualVersion++;
                _pendingManualPowerOn = powerOn;
                _pendingManualMode = mode;
                _pendingManualFavoriteLevel = level;
                _manualTargetKind = kind; _manualTargetPowerOn = powerOn;
                _manualTargetMode = mode; _manualTargetFavoriteLevel = level;
                _manualConfirmPending = false; _manualConfirmSince = NoDeadline;
                HoldUntil = NoDeadline;
                BoostUntil = NoDeadline;
                _hasInitialState = false;
                _lastAppliedDeviceState = null; _lastAppliedHotLevel = -1;
                _justEndedBoost = false;
                GameActive = false;
                GameName = null;
                _pendingPolicyReset = true;
                _commandVersion++;
                Monitor.PulseAll(_gate);
            }
            PersistManualOverride(true);
            AppLog.Info("已进入持续手动控制：" + logText);
        }

        private void PersistManualOverride(bool value)
        {
            try
            {
                _cfg.Set("control.manualOverride", value);
                _cfg.Save();
            }
            catch (Exception ex) { AppLog.Warn("保存手动控制状态失败：" + ex.Message); }
        }

        public ControllerSnapshot GetSnapshot()
        {
            lock (_gate)
            {
                double mono = NowSec();
                DateTime wallNow = DateTime.Now;
                return new ControllerSnapshot
                {
                    Online = Online, HasConnection = (_connection != null), DryRun = DryRun,
                    ActiveStrategy = _strategy,
                    GameActive = GameActive,
                    ManualOverride = _manualOverride, ManualPending = (_pendingManualKind != 0 || _manualConfirmPending),
                    ManualTargetKind = _manualTargetKind, ManualTargetPowerOn = _manualTargetPowerOn,
                    ManualTargetMode = _manualTargetMode, ManualTargetFavoriteLevel = _manualTargetFavoriteLevel,
                    IsPaused = mono < HoldUntil,
                    IsBoosting = mono < BoostUntil,
                    State = State, GameName = GameName, DecisionSource = DecisionSource,
                    LastDecisionReason = LastDecisionReason,
                    CpuTemp = CpuTemp, GpuTemp = GpuTemp, SlowTemp = SlowTemp,
                    CpuLoad = CpuLoad, GpuLoad = GpuLoad,
                    HoldUntil = mono < HoldUntil ? wallNow.AddSeconds(HoldUntil - mono) : DateTime.MinValue,
                    BoostUntil = mono < BoostUntil ? wallNow.AddSeconds(BoostUntil - mono) : DateTime.MinValue,
                    RunningGames = _games.RunningProcesses,
                    LastStatus = LastStatus, StatusAgeSeconds = _lastStatusMono == NoDeadline ? -1 : mono - _lastStatusMono, LastSnapshot = LastSnapshot,
                    TempHistorySeq = TempHistorySeq, ApplyCount = ApplyCount
                };
            }
        }

        private int ApplyQueuedCommands()
        {
            bool resetTimers = false, resetAll = false;
            MiIoClient oldDevice = null;
            lock (_gate)
            {
                double now = NowSec();
                if (_pendingReconnect)
                {
                    oldDevice = _device;
                    _device = null;
                    Online = false;
                    _lastConnectAttempt = NoDeadline;
                    _pendingReconnect = false;
                }
                if (_pendingResume)
                {
                    HoldUntil = NoDeadline;
                    BoostUntil = NoDeadline;
                    _hasInitialState = false;
                    _lastAppliedDeviceState = null; _lastAppliedHotLevel = -1;
                    resetAll = true;
                    _pendingResume = false;
                }
                if (_pendingPause)
                {
                    BoostUntil = NoDeadline;
                    HoldUntil = now + _pendingPauseMinutes * 60.0;
                    _justEndedBoost = false;
                    resetAll = true;
                    _pendingPause = false;
                }
                if (_pendingBoost)
                {
                    HoldUntil = NoDeadline;
                    BoostUntil = now + _pendingBoostMinutes * 60.0;
                    ManualSuppressUntil = now + 15;
                    resetTimers = true;
                    _pendingBoost = false;
                }
                if (_pendingCancelBoost)
                {
                    BoostUntil = NoDeadline;
                    _justEndedBoost = true;
                    resetTimers = true;
                    _pendingCancelBoost = false;
                }
                if (resetAll)
                {
                    _policy.ResetTimers();
                    _policy.ResetHistory();
                    Sensors.ResetHistory();
                }
                else if (resetTimers) _policy.ResetTimers();
                if (oldDevice != null) oldDevice.Close();
                return _commandVersion;
            }
        }

        private void Run(ControlLoop loop)
        {
            int interval = _cfg.GetInt("control.sampleIntervalSec", 1);
            if (interval < 1) interval = 1;
            if (interval > 3600) interval = 3600; // 防 interval*1000 溢出成负值让 Monitor.Wait 抛异常
            try
            {
                while (!loop.Stop && !SessionWatch.SessionEnding)
                {
                    try { Cycle(); }
                    catch (Exception ex) { AppLog.Error("控制循环异常：" + ex.Message); }
                    lock (_gate)
                    {
                        if (!loop.Stop && !SessionWatch.SessionEnding) Monitor.Wait(_gate, interval * 1000);
                    }
                }
            }
            finally
            {
                lock (_gate)
                {
                    if (_loop == loop)
                    {
                        _loop = null;
                        if (loop.Stop)
                        {
                            if (_device != null) { _device.Close(); _device = null; }
                            Online = false;
                        }
                    }
                }
            }
        }

        internal static int ConfiguredLevel(AppConfig cfg, string path, int fallback)
        {
            return GameRuleCodec.ClampLevel(cfg.GetInt(path, fallback));
        }

        private int MaxFavoriteLevelForDevice()
        {
            if (_device != null && _device.IsMiot) return _device.MaxFavoriteLevel;
            if (_connection != null) return MiotPurifierCatalog.MaxFavoriteLevelForModel(_connection.Model);
            return MiotPurifierCatalog.LegacyMaxFavoriteLevel;
        }

        private int ClampFavoriteLevel(int level)
        {
            if (level < 0) return 0;
            int max = MaxFavoriteLevelForDevice();
            return level > max ? max : level;
        }

        internal static bool SkipWithoutTemperature(double? slowNow, string gameHit,
            bool gameCooldownActive, bool boostActive, PolicyDecision decision)
        {
            if (slowNow.HasValue || boostActive) return false;
            if (!string.IsNullOrEmpty(gameHit) || gameCooldownActive) return false;
            if (decision != null && decision.ForceNow) return false;
            return true;
        }

        private void Cycle()
        {
            if (StopRequested) return;
            int commandVersion = ApplyQueuedCommands();
            bool pendingPolicyReset;
            lock (_gate) { pendingPolicyReset = _pendingPolicyReset; _pendingPolicyReset = false; }
            if (pendingPolicyReset)
            {
                _policy.ResetTimers();
                _policy.ResetHistory();
                Sensors.ResetHistory();
            }
            double now = NowSec();
            bool dryRun = DryRun;
            if (now < HoldUntil)
            {
                // 暂停期间仍刷新设备时间戳，确保关机包不会被设备按旧 ts 静默丢弃
                if (Online && _device != null && (now - _lastTsRefresh) >= 30)
                {
                    try { if (_device.EnsureFreshStamp(0)) _lastTsRefresh = now; }
                    catch (Exception ex) { AppLog.DebugThrottled("hold-stamp", "暂停期间刷新设备时间戳失败：" + ex.Message, 300); }
                }
                return;
            }
            if (HoldUntil != NoDeadline && now >= HoldUntil)
            {
                lock (_gate)
                {
                    HoldUntil = NoDeadline;
                    _hasInitialState = false;
                    _lastAppliedDeviceState = null; _lastAppliedHotLevel = -1;
                    _policy.ResetTimers();
                    _policy.ResetHistory();
                    Sensors.ResetHistory();
                }
            }

            if (!EnsureConnected(now)) return;

            Dictionary<string, object> status = ReadStatusCached();
            if (status == null) return;
            lock (_gate) { LastStatus = status; }

            string gameHit = _games.Check();
            GameRule activeRule = _games.ActiveRule;
            if (activeRule != null) _lastGameLevel = GameRuleCodec.ClampLevel(activeRule.Level);
            lock (_gate) { GameName = gameHit; GameActive = !string.IsNullOrEmpty(gameHit); }
            bool gpuSkip = !string.IsNullOrEmpty(gameHit) ||
                           (now < _policy.GameCooldownUntil);

            // 手动控制只停自动决策；温度/负载采样照常，主窗口温度和圆环才跟得上实时温度。
            int loadWin = _cfg.GetInt("control.loadWindowSec", 4);
            AvgSample load = Sensors.UpdateCpuLoad(loadWin);
            AvgSample gpuUtil = gpuSkip ? new AvgSample() : Sensors.UpdateGpuUtil(loadWin);
            int medianWindow = _cfg.GetInt("control.medianWindow", 3);
            int slowSec = _cfg.GetInt("control.cpuTempGuardWindowSec", 8);
            int slowWindow = Math.Max(3, (int)Math.Ceiling(slowSec / (double)Math.Max(1, _cfg.GetInt("control.sampleIntervalSec", 1))));
            TempSnapshot snap = Sensors.GetSnapshot(_cfg, gpuSkip, medianWindow, slowWindow);

            lock (_gate)
            {
                CpuTemp = snap.Cpu; GpuTemp = snap.Gpu;
                SlowTemp = snap.SlowFiltered;
                CpuLoad = load.Average; GpuLoad = gpuUtil.Average;
                LastSnapshot = snap;
                double? ringVal = snap.SlowFiltered.HasValue ? snap.SlowFiltered : snap.Combined;
                if (ringVal.HasValue)
                {
                    _tempRing[_tempRingNext] = ringVal.Value;
                    _tempRingNext = (_tempRingNext + 1) % _tempRing.Length;
                    if (_tempRingCount < _tempRing.Length) _tempRingCount++;
                    TempHistorySeq++;
                }
            }

            if (StepManualControl(now, status)) return;

            if (gameHit != _gameLogged)
            {
                if (!string.IsNullOrEmpty(gameHit))
                    AppLog.Info("检测到游戏进程 " + gameHit + "：游戏期间按规则档位强制强档，暂停 GPU 轮询");
                else
                    AppLog.Info("游戏进程已退出：再保 " + _cfg.GetInt("control.gameCooldownSec", 10) + " 秒后交还判定");
                _gameLogged = gameHit;
            }

            if (CommandChanged(commandVersion)) return;
            double? slowNow = snap.SlowFiltered.HasValue ? snap.SlowFiltered : snap.Combined;
            if (slowNow.HasValue) _policy.AddTempSample(slowNow.Value);

            string strategy = _strategy;
            PolicyDecision decision;
            if (strategy == "temp2")
                decision = _policy.DecideTwoState(_cfg, slowNow, snap.Cpu, load.Average, gpuUtil.Average, gameHit);
            else if (strategy == "tempLegacy")
                decision = _policy.DecideTemp(_cfg, slowNow, snap.Cpu, load.Average, gpuUtil.Average, gameHit);
            else if (strategy == "custom")
                decision = _policy.DecideCustomCurve(_cfg, slowNow, gameHit);
            else
                decision = _policy.DecideSmartTemp(_cfg, slowNow, snap.Cpu, snap.Gpu, load.Average, gpuUtil.Average, gameHit);
            if (strategy == "custom" && decision != null && decision.TargetLevel >= 0)
                _customLevel = decision.TargetLevel;

            bool boostActive = now < BoostUntil;
            if (BoostUntil != NoDeadline && !boostActive)
            {
                lock (_gate) { BoostUntil = NoDeadline; _justEndedBoost = true; _policy.ResetTimers(); }
                AppLog.Info("强风助推时间到，自动交还智能温控");
            }

            bool gameCooldownActive = now < _policy.GameCooldownUntil;
            if (SkipWithoutTemperature(slowNow, gameHit, gameCooldownActive, boostActive, decision))
            {
                if ((now - _lastNoTempWarnAt) >= 300)
                {
                    AppLog.Warn("没有可用的温度数据，跳过本次调节");
                    _lastNoTempWarnAt = now;
                }
                return;
            }

            int fallbackHotLevel = ConfiguredLevel(_cfg, "control.favoriteLevel", 4);
            int hotLevel;
            if (boostActive) hotLevel = fallbackHotLevel;
            else if (strategy == "custom" && !gameCooldownActive && decision != null && decision.TargetLevel >= 0)
                hotLevel = GameRuleCodec.ClampLevel(decision.TargetLevel);
            else hotLevel = GameRuleCodec.ResolveHotLevel(activeRule, gameCooldownActive, _lastGameLevel, fallbackHotLevel);
            hotLevel = ClampFavoriteLevel(hotLevel);
            string deviceState = GetDeviceState(status, hotLevel);
            if (boostActive)
            {
                int remainMin = Math.Max(1, (int)Math.Ceiling((BoostUntil - now) / 60.0));
                decision = new PolicyDecision
                {
                    State = PurifierState.Hot, Source = "boost",
                    Reason = "强风助推（剩余约 " + remainMin + " 分钟）",
                    ForceNow = deviceState != "hot"
                };
            }
            if (!_hasInitialState && (deviceState == "cool" || deviceState == "low" || deviceState == "hot"))
            {
                _policy.State = deviceState == "cool" ? PurifierState.Cool :
                                deviceState == "low" ? PurifierState.Low : PurifierState.Hot;
                _hasInitialState = true;
                lock (_gate) { State = _policy.State; }
                _lastAppliedDeviceState = deviceState;
                int initialLevel = MiIoClient.GetInt(status, "favorite_level", -1);
                if (initialLevel >= 0) _lastAppliedHotLevel = initialLevel;
            }
            else if (!_hasInitialState && (activeRule != null || gameCooldownActive))
            {
                int initialLevel = MiIoClient.GetInt(status, "favorite_level", -1);
                if (initialLevel >= 0) _lastAppliedHotLevel = initialLevel;
            }
            else if (!_hasInitialState && strategy == "custom" && deviceState == "drift")
            {
                // 自定义曲线的档位随温度变化，启动时设备很可能停在“非当前档位”，不能判为手动干预。
                _policy.State = PurifierState.Hot;
                _hasInitialState = true;
                lock (_gate) { State = _policy.State; }
                _lastAppliedDeviceState = "hot";
                int initialLevel = MiIoClient.GetInt(status, "favorite_level", -1);
                if (initialLevel >= 0) _lastAppliedHotLevel = initialLevel;
            }
            if (deviceState == "cool" || deviceState == "low")
            {
                int observedLevel = MiIoClient.GetInt(status, "favorite_level", -1);
                if (observedLevel >= 0) _lastAppliedHotLevel = observedLevel;
            }

            bool recentApply = (now - _lastApplyAt) < 25;
            string manualReason = null;
            if (dryRun)
            {
                // 影子模式不下发设备，设备现状与决策不同属正常，不能判为手动干预
                lock (_gate) { HoldUntil = NoDeadline; }
            }
            else if (boostActive)
            {
                manualReason = null;
            }
            else if (now < ManualSuppressUntil)
            {
                manualReason = null;
            }
            else if (recentApply)
            {
                manualReason = null;
            }
            else if (deviceState == "off") manualReason = "净化器被关闭";
            else if (deviceState == "other") manualReason = "模式被改为 " + MiIoClient.GetString(status, "mode");
            else if (deviceState == "drift")
            {
                int actualLevel = MiIoClient.GetInt(status, "favorite_level", -1);
                if (_lastAppliedHotLevel < 0 || actualLevel != _lastAppliedHotLevel)
                    manualReason = "档位被改为 " + MiIoClient.GetString(status, "favorite_level");
            }
            else if (_lastAppliedDeviceState != null && deviceState != _lastAppliedDeviceState)
                manualReason = "状态被改为 " + MiIoClient.GetString(status, "mode");

            if (manualReason != null)
            {
                lock (_gate)
                {
                    _manualOverride = true;
                    _pendingManualKind = 0;
                    _manualConfirmPending = false; _manualConfirmSince = NoDeadline;
                    _manualTargetKind = 0; _manualTargetMode = null; _manualTargetFavoriteLevel = -1;
                    HoldUntil = NoDeadline;
                    BoostUntil = NoDeadline;
                    _policy.ResetTimers();
                    _policy.ResetHistory();
                    Sensors.ResetHistory();
                }
                PersistManualOverride(true);
                AppLog.Warn("检测到手动干预（" + manualReason + "），进入持续手动控制；点击恢复自动温控后才会重新接管");
                return;
            }

            if ((now - _lastDebugStatusAt) >= 15)
            {
                _lastDebugStatusAt = now;
                double upSec = strategy == "temp2" ? _policy.Two.HotSeconds : _policy.Smart.UpSeconds;
                double downSec = strategy == "temp2" ? _policy.Two.CoolSeconds : _policy.Smart.DownSeconds;
                AppLog.Debug(string.Format(CultureInfo.InvariantCulture,
                    "心跳[{0}]：设备={1} 决策={2} CPU={3}°C 慢中值={4}°C 升计={5:F0}s 降计={6:F0}s 原因={7}",
                    strategy, deviceState, StateName(decision.State),
                    snap.Cpu.HasValue ? snap.Cpu.Value.ToString("F1", CultureInfo.InvariantCulture) : "--",
                    slowNow.HasValue ? slowNow.Value.ToString("F1", CultureInfo.InvariantCulture) : "--",
                    upSec, downSec, decision.Reason));
            }

            if (_justEndedBoost) { decision.ForceNow = true; _justEndedBoost = false; }
            int minApply = _cfg.GetInt("control.minApplyIntervalSec", 20);
            bool changed = deviceState != StateName(decision.State);
            bool applyGapOk = decision.ForceNow || (now - _lastApplyAt) >= minApply;
            if (changed && applyGapOk)
            {
                // 用户在决策期间发出的新命令优先；丢弃这次尚未下发的旧决定。
                if (CommandChanged(commandVersion)) return;
                if (StopRequested) return;
                string cpuText = snap.Cpu.HasValue ? snap.Cpu.Value.ToString("N1", CultureInfo.InvariantCulture) : "--";
                string gpuText = snap.Gpu.HasValue ? snap.Gpu.Value.ToString("N1", CultureInfo.InvariantCulture) : "--";
                string slowText = slowNow.HasValue ? slowNow.Value.ToString("N1", CultureInfo.InvariantCulture) : "--";
                string loadText = load.Average.HasValue ? load.Average.Value.ToString("N0", CultureInfo.InvariantCulture) : "--";
                string utilText = gpuUtil.Average.HasValue ? gpuUtil.Average.Value.ToString("N0", CultureInfo.InvariantCulture) : "--";
                string gameText = !string.IsNullOrEmpty(gameHit) ? "[游戏锁 " + gameHit + "] " : "";
                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0}CPU 负载 {1}% · GPU 占用 {2}% · 温度 CPU {3}°C / GPU {4}°C（慢中值 {5}°C）→ {6} [{7}]",
                    gameText, loadText, utilText, cpuText, gpuText, slowText, StateText(decision.State), decision.Reason);
                if (dryRun)
                {
                    bool stateChanged = _lastShadowLogAt == NoDeadline || decision.State != _lastShadowState;
                    if (stateChanged || (now - _lastShadowLogAt) >= 60)
                    {
                        AppLog.Info("[影子模式] " + line + "（不下发设备）");
                        _lastShadowLogAt = now;
                        _lastShadowState = decision.State;
                    }
                    lock (_gate)
                    {
                        State = decision.State;
                        DecisionSource = decision.Source;
                        LastDecisionReason = decision.Reason;
                    }
                }
                else
                {
                    try
                    {
                        if (!WriteDeviceState(decision.State, hotLevel)) return;
                        lock (_gate)
                        {
                            State = decision.State;
                            DecisionSource = decision.Source;
                            LastDecisionReason = decision.Reason;
                            _lastApplyAt = NowSec();
                            _lastAppliedDeviceState = StateName(decision.State);
                            if (decision.State == PurifierState.Hot) _lastAppliedHotLevel = hotLevel;
                            else if (decision.State == PurifierState.Low) _lastAppliedHotLevel = ClampFavoriteLevel(ConfiguredLevel(_cfg, "control.lowLevel", 2));
                            ApplyCount++;
                        }
                        AppLog.Info(line);
                    }
                    catch (Exception ex)
                    {
                        // 单次下发失败不应直接断开连接造成每 3 秒重连死循环：限频到 minApply 后再重试
                        AppLog.Error("切换状态失败：" + ex.Message + "（保持连接，下个周期限频重试）");
                        lock (_gate) { _lastApplyAt = NowSec(); }
                    }
                }
            }
            else
            {
                lock (_gate)
                {
                    State = decision.State;
                    DecisionSource = decision.Source;
                    LastDecisionReason = decision.Reason;
                }
            }
        }

        private bool StepManualControl(double now, Dictionary<string, object> status)
        {
            int kind, ver, level;
            bool powerOn, confirm;
            string mode;
            lock (_gate)
            {
                if (!_manualOverride) return false;
                kind = _pendingManualKind;
                ver = _pendingManualVersion;
                powerOn = _pendingManualPowerOn;
                mode = _pendingManualMode;
                level = _pendingManualFavoriteLevel;
                confirm = _manualConfirmPending;
            }
            if (kind == 0)
            {
                if (!confirm) return true;
                bool matched;
                lock (_gate) matched = ManualTargetMatchesLocked(status);
                if (matched)
                {
                    lock (_gate)
                    {
                        _manualConfirmPending = false; _manualConfirmSince = NoDeadline;
                        _manualTargetKind = 0; _manualTargetMode = null; _manualTargetFavoriteLevel = -1;
                    }
                    AppLog.Info("手动控制状态已由设备确认");
                }
                else if (_manualConfirmSince != NoDeadline && (now - _manualConfirmSince) >= 10)
                {
                    lock (_gate)
                    {
                        _manualConfirmPending = false; _manualConfirmSince = NoDeadline;
                        _manualTargetKind = 0; _manualTargetMode = null; _manualTargetFavoriteLevel = -1;
                    }
                    AppLog.Warn("手动控制命令未在 10 秒内得到设备状态确认，保持持续手动状态");
                }
                return true;
            }
            if (_lastManualAttemptAt != NoDeadline && (now - _lastManualAttemptAt) < 2) return true;
            try
            {
                lock (MiIoClient.DeviceWriteGate)
                {
                    if (StopRequested) return true;
                    if (kind == 1 || kind == 2)
                    {
                        _device.SetPower(powerOn);
                    }
                    else if (kind == 3)
                    {
                        _device.SetMode(mode);
                    }
                    else if (kind == 4)
                    {
                        if (!string.Equals(MiIoClient.GetString(status, "mode"), "favorite", StringComparison.OrdinalIgnoreCase))
                        {
                            _device.SetMode("favorite");
                            Thread.Sleep(250);
                        }
                        if (StopRequested) return true;
                        _device.SetLevel(level);
                    }
                }
                lock (_gate)
                {
                    if (ver == _pendingManualVersion)
                    {
                        _pendingManualKind = 0;
                        _manualConfirmPending = true;
                        _manualConfirmSince = now;
                    }
                    // 保留上一次设备状态作为界面占位，只让缓存立即失效；新状态到达后再整体替换。
                    _lastStatusMono = NoDeadline;
                    _lastApplyAt = now;
                    LastDecisionReason = "手动控制中";
                    State = PurifierState.Cool;
                }
                _lastManualAttemptAt = NoDeadline;
                AppLog.Info("手动控制命令已下发，等待设备状态确认");
            }
            catch (Exception ex)
            {
                _lastManualAttemptAt = now;
                if ((now - _lastManualErrorAt) >= 10)
                {
                    _lastManualErrorAt = now;
                    AppLog.Error("手动控制命令下发失败，稍后重试：" + ex.Message);
                }
            }
            return true;
        }

        private bool ManualTargetMatchesLocked(Dictionary<string, object> status)
        {
            if (status == null) return false;
            int kind = _manualTargetKind;
            if (kind == 1 || kind == 2)
            {
                string p = MiIoClient.GetString(status, "power");
                bool on = string.Equals(p, "on", StringComparison.OrdinalIgnoreCase);
                return on == _manualTargetPowerOn;
            }
            if (kind == 3)
            {
                return string.Equals(MiIoClient.GetString(status, "mode"), _manualTargetMode, StringComparison.OrdinalIgnoreCase);
            }
            if (kind == 4)
            {
                return string.Equals(MiIoClient.GetString(status, "mode"), "favorite", StringComparison.OrdinalIgnoreCase) &&
                       MiIoClient.GetInt(status, "favorite_level", -1) == _manualTargetFavoriteLevel;
            }
            return true;
        }

        private bool CommandChanged(int version)
        {
            lock (_gate) return _commandVersion != version;
        }

        private bool EnsureConnected(double now)
        {
            if (Online && _device != null) return true;
            if (_connection == null)
            {
                lock (_gate) Online = false;
                return false;
            }
            // 设备连接和广播发现都可能阻塞数百毫秒；只在控制线程执行，
            // 界面读取快照时不持有这把状态锁。
            TryRediscover(now);
            int retry = _cfg.GetInt("lifecycle.retryIntervalSec", 30);
            double offlineFor = _offlineSince == NoDeadline ? 0 : (now - _offlineSince);
            if ((now - _startedAt) < 180 || offlineFor < 120) retry = 3;
            else if (offlineFor < 600) retry = 10;
            if ((now - _lastConnectAttempt) < retry) return false;
            _lastConnectAttempt = now;
            string ip = _connection.Address;
            string token = _connection.Token;
            if (_device != null) _device.Close();
            _device = DeviceClientFactory(ip, token, 800);
            _device.EnableMiot(_connection.Model);
            if (!_device.Connect())
            {
                RegisterFailure("无法连接净化器", "UDP 54321 超时");
                return false;
            }
            if (!IsExpectedDevice(_connection, _device.DeviceId))
            {
                _device.Close();
                _device = null;
                RegisterFailure("设备身份不匹配", "地址上的设备与已绑定设备不同");
                return false;
            }
            lock (_gate) Online = true;
            RegisterSuccess();
            ManualSuppressUntil = NowSec() + 30;
            AppLog.Info("设备已连接");
            return true;
        }

        private void TryRediscover(double now)
        {
            if (_connection == null) return;
            if (_offlineSince == NoDeadline) return;
            int minGap = (now - _startedAt) < 180 ? 5 : 60;
            if ((now - _offlineSince) < minGap) return;
            if ((now - _lastDiscoverAt) < minGap) return;
            _lastDiscoverAt = now;
            long expected = _device != null && _device.DeviceId > 0 ? _device.DeviceId : _connection.DeviceId;
            if (expected <= 0) return; // 还没有已确认的 DID 时不做广播发现，避免锁到别的设备
            string found = _findOnLan(expected, 900);
            if (string.IsNullOrEmpty(found) || found == _connection.Address) return;
            if (!VerifyRediscoveredCandidate(found, expected)) return;
            AppLog.Info("广播发现净化器在新地址，已自动切换");
            _connection = _connection.WithAddress(found);
            TrySaveConnection();
            SessionWatch.UpdateEndpoint(_connection.Address, _connection.Token,
                _cfg.GetBool("lifecycle.powerOffAtShutdown", true), _connection.DeviceId, _connection.Model);
        }

        // 广播发现未认证：候选新地址必须先用 token 通过 get_prop 认证探测，才能替换已保存连接与关机端点。
        internal Func<string, string, long, bool> VerifyRediscoveredCandidateHook { get; set; }

        private bool VerifyRediscoveredCandidate(string address, long expectedDeviceId)
        {
            Func<string, string, long, bool> hook = VerifyRediscoveredCandidateHook;
            if (hook != null)
            {
                try { return hook(address, _connection.Token, expectedDeviceId); }
                catch { return false; }
            }
            MiIoClient probe = null;
            try
            {
                probe = DeviceClientFactory(address, _connection.Token, 800);
                probe.EnableMiot(_connection.Model);
                if (!probe.Connect()) return false;
                if (probe.DeviceId <= 0 || probe.DeviceId != expectedDeviceId) return false;
                Dictionary<string, object> status = probe.GetProp(new string[] { "power" });
                object power;
                return status != null && status.TryGetValue("power", out power) && power != null;
            }
            catch (Exception ex)
            {
                AppLog.DebugThrottled("rediscover-verify", "重发现候选验证异常：" + ex.Message, 300);
                return false;
            }
            finally { if (probe != null) { try { probe.Close(); } catch { } } }
        }

        private void TrySaveConnection()
        {
            if (!_persistConnection || _credentials == null || _connection == null) return;
            try { _credentials.Save(_connection); }
            catch { AppLog.Warn("设备连接地址更新未能保存"); }
        }

        private void MarkStatusFresh()
        {
            double mono = NowSec();
            lock (_gate)
            {
                _lastStatusMono = mono;
                _lastTsRefresh = mono;
            }
        }

        private Dictionary<string, object> ReadStatusCached()
        {
            double mono = NowSec();
            if (LastStatus != null && _lastStatusMono != NoDeadline &&
                (mono - _lastStatusMono) < _cfg.GetInt("control.statusCacheSec", 3))
                return LastStatus;
            try
            {
                Dictionary<string, object> st = _device.GetProp(StatusProps);
                if (st != null)
                {
                    RegisterSuccess();
                    MarkStatusFresh();
                    return st;
                }
            }
            catch
            {
                Thread.Sleep(200);
                try
                {
                    Dictionary<string, object> st = _device.GetProp(StatusProps);
                    if (st != null)
                    {
                        AppLog.Debug("读取状态首次失败，重试后成功（不计为离线）");
                        RegisterSuccess();
                        MarkStatusFresh();
                        return st;
                    }
                }
                catch (Exception ex2)
                {
                    RegisterFailure("读取设备状态失败", ex2.Message);
                    lock (_gate) Online = false;
                    return null;
                }
            }
            return null;
        }

        private void RegisterSuccess()
        {
            if (_failStreak == 0 && _offlineSince == NoDeadline) return;
            if (_failStreak == 1 && _offlineSince == NoDeadline)
            {
                AppLog.Debug("单次无响应已恢复（不计为离线）");
            }
            else
            {
                int secs = _offlineSince == NoDeadline ? 0 :
                    (int)Math.Round(NowSec() - _offlineSince);
                AppLog.Info("设备恢复连接（离线约 " + secs + " 秒，连续失败 " + _failStreak + " 次）");
            }
            _failStreak = 0;
            _offlineSince = NoDeadline;
        }

        private void RegisterFailure(string where, string message)
        {
            _failStreak++;
            if (_failStreak < 2)
            {
                AppLog.Debug(where + "：" + message + "（首次无响应，已自动重试）");
                return;
            }
            if (_offlineSince == NoDeadline) _offlineSince = NowSec();
            double now = NowSec();
            if ((now - _lastOfflineLogAt) < 300) return;
            _lastOfflineLogAt = now;
            bool pingOk = PingHost(_connection == null ? "" : _connection.Address);
            AppLog.Warn(string.Format(CultureInfo.InvariantCulture,
                "设备连续第 {0} 次无响应（{1}）：{2}{3}，退避重试中",
                _failStreak, where, message,
                pingOk ? "（能 ping 通：设备在线但 miIO 无响应）" : "（ping 不通：设备掉线或换了 IP）"));
        }

        private static bool PingHost(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return false;
            try
            {
                using (Ping p = new Ping()) return p.Send(ip, 600).Status == IPStatus.Success;
            }
            catch { return false; }
        }

        private bool WriteDeviceState(PurifierState st, int hotLevel)
        {
            lock (MiIoClient.DeviceWriteGate)
            {
                if (StopRequested) return false;
                Dictionary<string, object> status = _device.GetProp(new string[] { "power" });
                if (MiIoClient.GetString(status, "power") != "on")
                {
                    if (StopRequested) return false;
                    _device.SetPower(true);
                    Thread.Sleep(400);
                }
                if (StopRequested) return false;
                if (st == PurifierState.Hot)
                {
                    _device.SetMode("favorite");
                    Thread.Sleep(250);
                    if (StopRequested) return false;
                    _device.SetLevel(ClampFavoriteLevel(hotLevel));
                }
                else if (st == PurifierState.Low)
                {
                    _device.SetMode("favorite");
                    Thread.Sleep(250);
                    if (StopRequested) return false;
                    _device.SetLevel(ClampFavoriteLevel(ConfiguredLevel(_cfg, "control.lowLevel", 2)));
                }
                else
                {
                    _device.SetMode("silent");
                }
                // 保留上一次设备状态作为界面占位，只让缓存失效（同手动下发路径），新状态到达后整体替换。
                _lastStatusMono = NoDeadline;
                return true;
            }
        }

        private string GetDeviceState(Dictionary<string, object> st, int hotLevel)
        {
            if (MiIoClient.GetString(st, "power") != "on") return "off";
            string mode = MiIoClient.GetString(st, "mode");
            if (mode == "silent") return "cool";
            if (mode == "favorite")
            {
                int fav = ClampFavoriteLevel(ConfiguredLevel(_cfg, "control.favoriteLevel", 4));
                int low = ClampFavoriteLevel(ConfiguredLevel(_cfg, "control.lowLevel", 2));
                int level = MiIoClient.GetInt(st, "favorite_level", -1);
                if (level == hotLevel) return "hot";
                if (hotLevel == fav && low != fav && level == low) return "low";
                return "drift";
            }
            return "other";
        }

        public static string StateName(PurifierState st)
        {
            if (st == PurifierState.Hot) return "hot";
            if (st == PurifierState.Low) return "low";
            return "cool";
        }

        public string StateText(PurifierState st)
        {
            if (st == PurifierState.Hot)
            {
                int fav = ClampFavoriteLevel((_strategy == "custom" && _customLevel >= 0) ? _customLevel : ConfiguredLevel(_cfg, "control.favoriteLevel", 4));
                return "最爱模式 " + AreaText(fav) + " ㎡（" + fav + " 档）";
            }
            if (st == PurifierState.Low)
            {
                int low = ClampFavoriteLevel(ConfiguredLevel(_cfg, "control.lowLevel", 2));
                return "最爱模式 " + AreaText(low) + " ㎡（" + low + " 档）";
            }
            return "睡眠模式 ≈ " + _cfg.GetNum("display.silentArea", 5.3).ToString("N1", CultureInfo.InvariantCulture) + " ㎡";
        }

        private string AreaText(int level)
        {
            double baseArea = _cfg.GetNum("display.areaBase", 10.7);
            double step = _cfg.GetNum("display.areaStep", 1.26);
            return (baseArea + step * (level - 1)).ToString("N1", CultureInfo.InvariantCulture);
        }

        public string ProbeReport()
        {
            // 这是只读诊断快照：绝不在这里打开套接字或替换控制器拥有的设备连接。
            ControllerSnapshot s = GetSnapshot();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== 连接自检（净控）==========");
            sb.AppendLine("说明：以下为控制循环最近一次状态，不额外访问设备。");
            sb.AppendLine("策略：" + _strategy +
                          "    影子模式：" + (s.DryRun ? "开（不下发控制）" : "关"));
            sb.AppendLine("设备连接：已由当前 Windows 用户加密保存（地址和令牌不显示）");
            if (s.Online)
            {
                double age = s.StatusAgeSeconds < 0 ? -1 : Math.Max(0, s.StatusAgeSeconds);
                sb.AppendLine("连接：在线" + (age >= 0 ? "；最近状态 " + age.ToString("N0", CultureInfo.InvariantCulture) + " 秒前" : "；等待状态"));
            }
            else sb.AppendLine("连接：离线或正在重连");
            sb.AppendLine("CPU 温度：" + (s.CpuTemp.HasValue ? s.CpuTemp.Value.ToString("N1", CultureInfo.InvariantCulture) + " °C" : "读取失败"));
            sb.AppendLine("GPU 温度：" + (s.GpuTemp.HasValue ? s.GpuTemp.Value.ToString("N1", CultureInfo.InvariantCulture) + " °C" : "读取失败"));
            sb.AppendLine("CPU 负载：" + (s.CpuLoad.HasValue ? s.CpuLoad.Value.ToString("N0", CultureInfo.InvariantCulture) + " %" : "--"));
            if (s.LastStatus != null && s.LastStatus.Count > 0)
            {
                Dictionary<string, object> st = s.LastStatus;
                sb.AppendLine("电源：" + (MiIoClient.GetString(st, "power") ?? "--") +
                              "  模式：" + (MiIoClient.GetString(st, "mode") ?? "--") +
                              "  档位：" + (MiIoClient.GetString(st, "favorite_level") ?? "--") +
                              "  转速：" + (MiIoClient.GetString(st, "motor1_speed") ?? "--") + " rpm");
            }
            else sb.AppendLine("设备状态：尚无缓存");
            return sb.ToString();
        }

    }
}
