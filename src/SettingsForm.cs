using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    public sealed class SettingsForm : Form
    {
        private sealed class StrategyOption
        {
            public string Value;
            public string Label;
            public StrategyOption(string value, string label) { Value = value; Label = label; }
            public override string ToString() { return Label; }
        }

        private readonly AppConfig _cfg;
        private readonly Controller _ctl;
        private readonly CredentialStore _credentials;
        private readonly ConnectionTester _tester;
        private readonly UiCompactPalette _palette;
        private readonly List<StrategyOption> _strategies = new List<StrategyOption>();
        private bool _testing;
        private bool _checkingUpdate;
        private bool _loadingAdvanced;
        private int _activeTab;
        internal Action DialogOpened;
        internal Action DialogClosed;
        internal Action CloseRequested;
        internal bool EmbeddedHost;

        private void BeginModal() { if (DialogOpened != null) DialogOpened(); }
        private void EndModal() { if (DialogClosed != null) DialogClosed(); }

        // 嵌入主窗口时（TopLevel=false）对话框必须归主窗口所有，否则会被置顶的主窗口遮住。
        private Form DialogOwner()
        {
            if (TopLevel) return this;
            Control parent = Parent;
            while (parent != null)
            {
                Form form = parent as Form;
                if (form != null && form.TopLevel) return form;
                parent = parent.Parent;
            }
            return this;
        }

        internal Button ConnectionTabButton { get; private set; }
        internal Button AdvancedTabButton { get; private set; }
        internal Panel ConnectionPanel { get; private set; }
        internal Panel AdvancedPanel { get; private set; }
        internal Label ConnectionSummaryLabel { get; private set; }
        internal Label ConnectionStatusLabel { get; private set; }
        internal Label AdvancedStatusLabel { get; private set; }
        internal Button TestConnectionButton { get; private set; }
        internal Button ChangeDeviceButton { get; private set; }
        internal Button UnbindButton { get; private set; }
        internal ComboBox StrategyBox { get; private set; }
        internal NumericUpDown HighThresholdBox { get; private set; }
        internal NumericUpDown LowThresholdBox { get; private set; }
        internal Label HighThresholdLabel { get; private set; }
        internal Label LowThresholdLabel { get; private set; }
        internal Label CurveSummaryLabel { get; private set; }
        internal Button EditCurveButton { get; private set; }
        private List<TempCurvePoint> _curvePoints = new List<TempCurvePoint>();
        internal CheckBox ShutdownPowerOffBox { get; private set; }
        internal NumericUpDown RetryIntervalBox { get; private set; }
        internal NumericUpDown LogKeepDaysBox { get; private set; }
        internal Button SaveButton { get; private set; }
        internal Button CloseButton { get; private set; }
        internal Button CheckUpdateButton { get; private set; }
        internal int ActiveTab { get { return _activeTab; } }

        public SettingsForm(AppConfig cfg, Controller ctl, CredentialStore credentials, int initialTab)
            : this(cfg, ctl, credentials, new ConnectionTester(), UiCompactPalette.Current(), initialTab)
        {
        }

        internal SettingsForm(AppConfig cfg, Controller ctl, CredentialStore credentials, ConnectionTester tester,
            UiCompactPalette palette, int initialTab)
        {
            if (cfg == null) throw new ArgumentNullException("cfg");
            if (ctl == null) throw new ArgumentNullException("ctl");
            if (credentials == null) throw new ArgumentNullException("credentials");
            _cfg = cfg;
            _ctl = ctl;
            _credentials = credentials;
            _tester = tester ?? new ConnectionTester();
            _palette = palette ?? UiCompactPalette.Current();
            BuildUi();
            LoadAdvancedSettings();
            ShowTab(initialTab);
        }

        private void BuildUi()
        {
            Text = Program.ProductName + " · 设置";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = true;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(300, 300);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(11f, FontStyle.Regular);

            Panel tabTrack = new Panel();
            tabTrack.Left = 12; tabTrack.Top = 8; tabTrack.Width = 276; tabTrack.Height = 30;
            tabTrack.BackColor = _palette.BackgroundSub;
            ApplyRoundRegion(tabTrack, 15);
            Controls.Add(tabTrack);

            ConnectionTabButton = NewTabButton("连接", 2, 2, 135, 26, tabTrack);
            ConnectionTabButton.Click += delegate { ShowTab(0); };
            tabTrack.Controls.Add(ConnectionTabButton);

            AdvancedTabButton = NewTabButton("高级设置", 138, 2, 136, 26, tabTrack);
            AdvancedTabButton.Click += delegate { ShowTab(1); };
            tabTrack.Controls.Add(AdvancedTabButton);

            ConnectionPanel = new Panel();
            ConnectionPanel.Left = 16; ConnectionPanel.Top = 40; ConnectionPanel.Width = 268; ConnectionPanel.Height = 206;
            ConnectionPanel.BackColor = _palette.Background;
            Controls.Add(ConnectionPanel);
            BuildConnectionPanel();

            AdvancedPanel = new Panel();
            AdvancedPanel.Left = 16; AdvancedPanel.Top = 40; AdvancedPanel.Width = 268; AdvancedPanel.Height = 206;
            AdvancedPanel.BackColor = _palette.Background;
            Controls.Add(AdvancedPanel);
            BuildAdvancedPanel();

            SaveButton = NewPrimaryButton("保存", 104, 252, 88, 32);
            SaveButton.AccessibleName = "保存高级设置";
            SaveButton.Click += delegate { SaveAdvancedSettings(); };
            Controls.Add(SaveButton);

            CloseButton = NewSecondaryButton("关闭", 200, 252, 84, 32);
            CloseButton.AccessibleName = "关闭设置";
            CloseButton.DialogResult = DialogResult.Cancel;
            CloseButton.Click += delegate { if (CloseRequested != null) CloseRequested(); };
            Controls.Add(CloseButton);

            CheckUpdateButton = NewSecondaryButton("检查更新", 12, 252, 84, 32);
            CheckUpdateButton.AccessibleName = "检查更新";
            CheckUpdateButton.Click += delegate { BeginCheckForUpdates(); };
            Controls.Add(CheckUpdateButton);

            CancelButton = CloseButton;
            ConnectionTabButton.TabIndex = 0;
            AdvancedTabButton.TabIndex = 1;
            CheckUpdateButton.TabIndex = 19;
            SaveButton.TabIndex = 20;
            CloseButton.TabIndex = 21;
        }

        private void BuildConnectionPanel()
        {
            int width = 244;
            Panel summaryCard = new Panel();
            summaryCard.Left = 0; summaryCard.Top = 0; summaryCard.Width = width; summaryCard.Height = 52;
            summaryCard.BackColor = _palette.BackgroundSub;
            ApplyRoundRegion(summaryCard, 8);
            ConnectionPanel.Controls.Add(summaryCard);

            ConnectionSummaryLabel = NewLabel("", 10, 5, width - 20, 42,
                UiTheme.Font(9.6f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft);
            ConnectionSummaryLabel.BackColor = _palette.BackgroundSub;
            summaryCard.Controls.Add(ConnectionSummaryLabel);

            TestConnectionButton = NewSecondaryButton("测试当前连接", 0, 56, 120, 26);
            TestConnectionButton.AccessibleName = "测试当前设备连接";
            TestConnectionButton.Click += delegate { BeginTestConnection(); };
            ConnectionPanel.Controls.Add(TestConnectionButton);

            ChangeDeviceButton = NewSecondaryButton("更换设备", 124, 56, 120, 26);
            ChangeDeviceButton.AccessibleName = "更换或连接设备";
            ChangeDeviceButton.Click += delegate { ChangeDevice(); };
            ConnectionPanel.Controls.Add(ChangeDeviceButton);

            UnbindButton = NewDangerButton("解除绑定", 0, 86, 244, 26);
            UnbindButton.AccessibleName = "解除本机设备绑定";
            UnbindButton.Click += delegate { ConfirmDetach(); };
            ConnectionPanel.Controls.Add(UnbindButton);

            ConnectionStatusLabel = NewLabel(
                "测试连接会实际读取一次设备状态。解除绑定只影响本机保存的数据。",
                0, 116, width, 36, UiTheme.Font(9.5f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft);
            ConnectionStatusLabel.AccessibleRole = AccessibleRole.StaticText;
            ConnectionPanel.Controls.Add(ConnectionStatusLabel);

            Panel line = new Panel();
            line.Left = 0; line.Top = 153; line.Width = width; line.Height = 1;
            line.BackColor = _palette.Line;
            ConnectionPanel.Controls.Add(line);

            string help =
                "更换设备会打开连接向导，成功后替换绑定。\r\n" +
                "解除绑定只删除本机数据，不影响米家 App。\r\n" +
                "不收集账号密码；令牌只在本机加密保存。";
            ConnectionPanel.Controls.Add(NewLabel(help, 0, 156, width, 50,
                UiTheme.Font(9.5f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft));

            TestConnectionButton.TabIndex = 0;
            ChangeDeviceButton.TabIndex = 1;
            UnbindButton.TabIndex = 2;
        }

        private void BuildAdvancedPanel()
        {
            int width = 244;
            AdvancedPanel.Controls.Add(NewLabel("温控策略", 0, 0, 58, 23,
                UiTheme.Font(10f, FontStyle.Bold), _palette.Text, ContentAlignment.MiddleLeft));
            StrategyBox = new ComboBox();
            StrategyBox.Left = 60; StrategyBox.Top = 0; StrategyBox.Width = 184;
            StrategyBox.DropDownStyle = ComboBoxStyle.DropDownList;
            StrategyBox.FlatStyle = FlatStyle.Flat;
            StrategyBox.Font = UiTheme.Font(10f, FontStyle.Regular);
            StrategyBox.BackColor = InputBackground();
            StrategyBox.ForeColor = _palette.Text;
            StrategyBox.AccessibleName = "温控策略";
            StrategyBox.SelectedIndexChanged += delegate { OnStrategyChanged(); };
            AdvancedPanel.Controls.Add(StrategyBox);

            HighThresholdLabel = NewLabel("升高阈值 (°C)", 0, 26, 140, 22,
                UiTheme.Font(10f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft);
            AdvancedPanel.Controls.Add(HighThresholdLabel);
            HighThresholdBox = NewDecimalBox(161, 25, 83, 0m, 120m, 0.5m);
            HighThresholdBox.AccessibleName = "升高阈值";
            AdvancedPanel.Controls.Add(HighThresholdBox);

            LowThresholdLabel = NewLabel("回落阈值 (°C)", 0, 52, 140, 22,
                UiTheme.Font(10f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft);
            AdvancedPanel.Controls.Add(LowThresholdLabel);
            LowThresholdBox = NewDecimalBox(161, 51, 83, 0m, 120m, 0.5m);
            LowThresholdBox.AccessibleName = "回落阈值";
            AdvancedPanel.Controls.Add(LowThresholdBox);

            CurveSummaryLabel = NewLabel("", 0, 24, width, 30,
                UiTheme.Font(9.2f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft);
            CurveSummaryLabel.AccessibleRole = AccessibleRole.StaticText;
            AdvancedPanel.Controls.Add(CurveSummaryLabel);

            EditCurveButton = NewSecondaryButton("编辑曲线…", 0, 54, width, 24);
            EditCurveButton.AccessibleName = "编辑自定义温控曲线";
            EditCurveButton.Font = UiTheme.Font(10f, FontStyle.Regular);
            EditCurveButton.Click += delegate { EditCurve(); };
            AdvancedPanel.Controls.Add(EditCurveButton);

            ShutdownPowerOffBox = new CheckBox();
            ShutdownPowerOffBox.Left = 0; ShutdownPowerOffBox.Top = 78; ShutdownPowerOffBox.Width = width; ShutdownPowerOffBox.Height = 22;
            ShutdownPowerOffBox.Text = "Windows 关机时关闭净化器";
            ShutdownPowerOffBox.Font = UiTheme.Font(9.8f, FontStyle.Regular);
            ShutdownPowerOffBox.ForeColor = _palette.Text;
            ShutdownPowerOffBox.BackColor = Color.Transparent;
            ShutdownPowerOffBox.UseVisualStyleBackColor = false;
            ShutdownPowerOffBox.AccessibleName = "Windows 关机时关闭净化器";
            AdvancedPanel.Controls.Add(ShutdownPowerOffBox);

            AdvancedPanel.Controls.Add(NewLabel("断线重连间隔（秒）", 0, 104, 150, 22,
                UiTheme.Font(9.8f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            RetryIntervalBox = NewIntBox(161, 103, 83, 3m, 3600m);
            RetryIntervalBox.AccessibleName = "断线重连间隔秒数";
            AdvancedPanel.Controls.Add(RetryIntervalBox);

            AdvancedPanel.Controls.Add(NewLabel("日志保留天数", 0, 130, 150, 22,
                UiTheme.Font(9.8f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            LogKeepDaysBox = NewIntBox(161, 129, 83, 1m, 365m);
            LogKeepDaysBox.AccessibleName = "日志保留天数";
            AdvancedPanel.Controls.Add(LogKeepDaysBox);

            AdvancedStatusLabel = NewLabel("修改后点击“保存”。策略变更需重启程序。",
                0, 158, width, 44, UiTheme.Font(9.5f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft);
            AdvancedStatusLabel.AccessibleRole = AccessibleRole.StaticText;
            AdvancedPanel.Controls.Add(AdvancedStatusLabel);

            HighThresholdBox.ValueChanged += delegate { MarkAdvancedDirty(); };
            LowThresholdBox.ValueChanged += delegate { MarkAdvancedDirty(); };
            ShutdownPowerOffBox.CheckedChanged += delegate { MarkAdvancedDirty(); };
            RetryIntervalBox.ValueChanged += delegate { MarkAdvancedDirty(); };
            LogKeepDaysBox.ValueChanged += delegate { MarkAdvancedDirty(); };

            StrategyBox.TabIndex = 0;
            HighThresholdBox.TabIndex = 1;
            LowThresholdBox.TabIndex = 2;
            ShutdownPowerOffBox.TabIndex = 3;
            RetryIntervalBox.TabIndex = 4;
            LogKeepDaysBox.TabIndex = 5;
            EditCurveButton.TabIndex = 6;
        }

        private void LoadAdvancedSettings()
        {
            _loadingAdvanced = true;
            try
            {
                _strategies.Clear();
                _strategies.Add(new StrategyOption("temp2", "两态温控（默认）"));
                _strategies.Add(new StrategyOption("temp", "智能温控"));
                _strategies.Add(new StrategyOption("custom", "自定义曲线"));
                string current = (_cfg.GetStr("control.strategy", "temp2") ?? "temp2").Trim().ToLowerInvariant();
                StrategyBox.Items.Clear();
                int selected = -1;
                for (int i = 0; i < _strategies.Count; i++)
                {
                    StrategyBox.Items.Add(_strategies[i]);
                    if (string.Equals(_strategies[i].Value, current, StringComparison.OrdinalIgnoreCase)) selected = i;
                }
                if (selected < 0)
                {
                    StrategyOption legacy = new StrategyOption(current, current + "（当前）");
                    _strategies.Add(legacy);
                    StrategyBox.Items.Add(legacy);
                    selected = StrategyBox.Items.Count - 1;
                }
                StrategyBox.SelectedIndex = selected;
                _curvePoints = new List<TempCurvePoint>(TempCurve.Load(_cfg));
                ShutdownPowerOffBox.Checked = _cfg.GetBool("lifecycle.powerOffAtShutdown", true);
                RetryIntervalBox.Value = ClampDecimal(_cfg.GetInt("lifecycle.retryIntervalSec", 30),
                    RetryIntervalBox.Minimum, RetryIntervalBox.Maximum);
                LogKeepDaysBox.Value = ClampDecimal(_cfg.GetInt("logging.keepDays", 14),
                    LogKeepDaysBox.Minimum, LogKeepDaysBox.Maximum);
                ApplyStrategyEditor();
            }
            finally { _loadingAdvanced = false; }
        }

        private void OnStrategyChanged()
        {
            if (_loadingAdvanced) return;
            ApplyStrategyEditor();
            MarkAdvancedDirty();
        }

        private void MarkAdvancedDirty()
        {
            if (_loadingAdvanced) return;
            SetAdvancedStatus("有未保存更改，修改后点击“保存”。", _palette.Muted);
        }

        private static bool IsCustomStrategy(string strategy)
        {
            return string.Equals(strategy, "custom", StringComparison.OrdinalIgnoreCase);
        }

        private string SelectedStrategyValue()
        {
            StrategyOption option = StrategyBox.SelectedItem as StrategyOption;
            return option == null ? "temp2" : option.Value;
        }

        private void ApplyStrategyEditor()
        {
            bool custom = IsCustomStrategy(SelectedStrategyValue());
            HighThresholdLabel.Visible = HighThresholdBox.Visible = !custom;
            LowThresholdLabel.Visible = LowThresholdBox.Visible = !custom;
            CurveSummaryLabel.Visible = EditCurveButton.Visible = custom;
            if (custom)
            {
                CurveSummaryLabel.Text = TempCurve.Describe(_curvePoints);
            }
            else
            {
                LoadThresholdsForSelectedStrategy();
            }
        }

        private void LoadThresholdsForSelectedStrategy()
        {
            StrategyOption option = StrategyBox.SelectedItem as StrategyOption;
            string strategy = option == null ? "temp2" : option.Value;
            if (IsCustomStrategy(strategy)) return;
            bool simple = strategy == "temp2" || strategy == "tempLegacy";
            double high = _cfg.GetNum(simple ? "control.tempOnC" : "control.stHighOnC", simple ? 68 : 72);
            double low = _cfg.GetNum(simple ? "control.tempOffC" : "control.stLowOnC", simple ? 64 : 66);
            HighThresholdBox.Value = ClampDecimal((decimal)high, HighThresholdBox.Minimum, HighThresholdBox.Maximum);
            LowThresholdBox.Value = ClampDecimal((decimal)low, LowThresholdBox.Minimum, LowThresholdBox.Maximum);
        }

        internal void ApplyCurvePoints(IList<TempCurvePoint> points)
        {
            _curvePoints = new List<TempCurvePoint>(TempCurve.PadToPoints(points));
            if (CurveSummaryLabel != null) CurveSummaryLabel.Text = TempCurve.Describe(_curvePoints);
            MarkAdvancedDirty();
        }

        private void EditCurve()
        {
            BeginModal();
            try
            {
                if (!EmbeddedHost) Hide();
                try
                {
                    using (CustomCurveForm dlg = new CustomCurveForm(_curvePoints, _palette))
                    {
                        if (UiNative.ShowDialog(dlg, DialogOwner()) == DialogResult.OK && dlg.Points != null)
                            ApplyCurvePoints(dlg.Points);
                    }
                }
                finally { if (!EmbeddedHost) Show(); }
            }
            finally { EndModal(); }
        }
        internal bool SaveAdvancedSettings()
        {
            StrategyOption option = StrategyBox.SelectedItem as StrategyOption;
            if (option == null) return false;
            bool custom = IsCustomStrategy(option.Value);
            decimal high = HighThresholdBox.Value;
            decimal low = LowThresholdBox.Value;
            if (!custom && high <= low)
            {
                SetAdvancedStatus("升高阈值必须大于回落阈值。", _palette.Error);
                return false;
            }
            if (custom)
            {
                string curveError;
                if (!TempCurve.Validate(_curvePoints, out curveError))
                {
                    SetAdvancedStatus(curveError ?? "自定义曲线无效。", _palette.Error);
                    return false;
                }
            }
            bool simple = option.Value == "temp2" || option.Value == "tempLegacy";
            string commitError;
            bool committed = _cfg.TryCommit(delegate(AppConfig target)
            {
                target.Set("control.strategy", option.Value);
                if (custom)
                {
                    TempCurve.Write(target, _curvePoints);
                }
                else
                {
                    target.Set(simple ? "control.tempOnC" : "control.stHighOnC", (double)high);
                    target.Set(simple ? "control.tempOffC" : "control.stLowOnC", (double)low);
                }
                target.Set("lifecycle.powerOffAtShutdown", ShutdownPowerOffBox.Checked);
                target.Set("lifecycle.retryIntervalSec", (int)RetryIntervalBox.Value);
                target.Set("logging.keepDays", (int)LogKeepDaysBox.Value);
            }, out commitError);
            if (!committed)
            {
                SetAdvancedStatus("保存失败。已恢复原设置，请检查当前用户的本地应用数据目录是否可写。", _palette.Error);
                return false;
            }
            string warning = _ctl.ReloadConfig();
            if (!string.IsNullOrEmpty(warning))
                SetAdvancedStatus("已保存。" + warning + "。", _palette.Muted);
            else
                SetAdvancedStatus("已保存，设置已生效。", _palette.StatusDot);
            return true;
        }
        internal void BindConnection(DeviceConnection connection, bool remember)
        {
            if (connection == null) throw new ArgumentNullException("connection");
            if (remember) _credentials.Save(connection);
            _ctl.PersistConnection = remember;
            _ctl.SetConnection(connection);
            RefreshConnectionState();
            SetConnectionStatus(remember
                ? "连接已保存，正在连接设备。"
                : "连接仅本次运行有效，本机未保存新连接。", _palette.StatusDot);
        }

        internal void DetachConnection()
        {
            _credentials.Delete();
            _ctl.PersistConnection = false;
            _ctl.SetConnection(null);
            RefreshConnectionState();
            SetConnectionStatus("已解除本机绑定。米家 App 中的设备不受影响。", _palette.Muted);
        }

        private void ConfirmDetach()
        {
            if (_ctl.Connection == null) return;
            bool answer;
            BeginModal();
            try
            {
                if (!EmbeddedHost) Hide();
                try
                {
                    answer = UiMessageBox.Confirm(
                        "解除绑定会删除本机保存的设备地址和令牌。\n米家 App 中的设备不会被移除。\n\n确定解除绑定吗？",
                        "解除绑定确认", false, true);
                }
                finally { if (!EmbeddedHost) Show(); }
            }
            finally { EndModal(); }
            if (!answer) return;
            try { DetachConnection(); }
            catch { SetConnectionStatus("无法删除本机连接数据。请检查用户数据目录权限后重试。", _palette.Error); }
        }

        private void ChangeDevice()
        {
            BeginModal();
            try
            {
                if (!EmbeddedHost) Hide();
                try
                {
                    using (ConnectionWizardForm wizard = new ConnectionWizardForm(_tester, null))
                    {
                        if (UiNative.ShowDialog(wizard, DialogOwner()) != DialogResult.OK || wizard.Connection == null) return;
                        try { BindConnection(wizard.Connection, wizard.RememberConnection); }
                        catch { SetConnectionStatus("无法保存新连接。当前绑定没有被替换。", _palette.Error); }
                    }
                }
                finally { if (!EmbeddedHost) Show(); }
            }
            finally { EndModal(); }
        }

        private void BeginCheckForUpdates()
        {
            if (_checkingUpdate) return;
            _checkingUpdate = true;
            CheckUpdateButton.Enabled = false;
            CheckUpdateButton.Text = "检查中…";
            try
            {
                UpdateCheck.CheckAsync(Program.Version, delegate(UpdateInfo info)
                {
                    try
                    {
                        if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)delegate { FinishCheckForUpdates(info); });
                    }
                    catch { }
                });
            }
            catch (Exception ex)
            {
                FinishCheckForUpdates(UpdateInfo.Fail(ex.Message));
            }
        }

        private void FinishCheckForUpdates(UpdateInfo info)
        {
            _checkingUpdate = false;
            try { CheckUpdateButton.Text = "检查更新"; CheckUpdateButton.Enabled = true; } catch { }
            if (IsDisposed || info == null) return;
            if (!info.Ok)
            {
                BeginModal();
                try { UiMessageBox.Info("检查更新失败，请检查网络连接后再试。", "检查更新"); }
                finally { EndModal(); }
                return;
            }
            if (info.UpdateAvailable)
            {
                bool open;
                BeginModal();
                try
                {
                    open = UiMessageBox.Confirm(
                        "发现新版本 v" + info.LatestVersion + "（当前 v" + Program.Version + "）。\n是否打开 GitHub 发布页下载？",
                        "检查更新", true, false);
                }
                finally { EndModal(); }
                if (open) { try { UiNative.OpenExternalUrl(info.ReleaseUrl); } catch { } }
                return;
            }
            BeginModal();
            try { UiMessageBox.Info("当前已是最新版本（v" + Program.Version + "）。", "检查更新"); }
            finally { EndModal(); }
        }

        private void BeginTestConnection()
        {
            if (_testing) return;
            DeviceConnection connection = _ctl.Connection;
            if (connection == null) return;
            _testing = true;
            UpdateConnectionButtons();
            SetConnectionStatus("正在测试当前连接…", _palette.Muted);
            string address = connection.Address;
            string token = connection.Token;
            ThreadPool.QueueUserWorkItem(delegate
            {
                ConnectionTestResult result;
                try { result = _tester.Test(address, token, 1200); }
                catch { result = ConnectionTestResult.Fail(ConnectionTestFailureKind.Device, "连接测试失败，请稍后重试。"); }
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((Action)delegate { FinishConnectionTest(result); });
                }
                catch { }
            });
        }

        private void FinishConnectionTest(ConnectionTestResult result)
        {
            if (IsDisposed) return;
            _testing = false;
            UpdateConnectionButtons();
            if (result != null && result.Success)
                SetConnectionStatus("连接成功：已读取到设备状态。", _palette.StatusDot);
            else
                SetConnectionStatus(result == null ? "连接测试失败，请稍后重试。" : result.Message, _palette.Error);
        }

        private void RefreshConnectionState()
        {
            DeviceConnection connection = _ctl.Connection;
            bool has = connection != null;
            bool online = has && _ctl.GetSnapshot().Online;
            if (has)
            {
                string model = string.IsNullOrWhiteSpace(connection.Model) ? "未知（未验证）" : connection.Model + "（未验证）";
                ConnectionSummaryLabel.Text = "已绑定设备：" + connection.Address + "\r\n型号：" + model +
                    " · 状态：" + (online ? "在线" : "正在连接或离线") +
                    (_ctl.PersistConnection ? "" : " · 仅本次运行（未保存）");
            }
            else
            {
                ConnectionSummaryLabel.Text = "尚未连接设备。\r\n使用连接向导发现兼容净化器，并录入一次设备令牌。";
            }
            ChangeDeviceButton.Text = has ? "更换设备" : "连接设备";
            UpdateConnectionButtons();
        }

        private void UpdateConnectionButtons()
        {
            bool has = _ctl.Connection != null;
            TestConnectionButton.Enabled = has && !_testing;
            UnbindButton.Enabled = has && !_testing;
            ChangeDeviceButton.Enabled = !_testing;
        }

        private void SetConnectionStatus(string text, Color color)
        {
            ConnectionStatusLabel.Text = text ?? "";
            ConnectionStatusLabel.ForeColor = color;
        }

        private void SetAdvancedStatus(string text, Color color)
        {
            AdvancedStatusLabel.Text = text ?? "";
            AdvancedStatusLabel.ForeColor = color;
        }

        internal void PlaceBottomRight()
        {
            StartPosition = FormStartPosition.Manual;
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = UiCompactPlacement.BottomRight(work, Size, 8);
        }

        internal void ShowTab(int index)
        {
            _activeTab = index == 1 ? 1 : 0;
            ConnectionPanel.Visible = _activeTab == 0;
            AdvancedPanel.Visible = _activeTab == 1;
            SaveButton.Visible = _activeTab == 1;
            StyleTab(ConnectionTabButton, _activeTab == 0);
            StyleTab(AdvancedTabButton, _activeTab == 1);
            if (_activeTab == 0)
            {
                RefreshConnectionState();
                try { ChangeDeviceButton.Focus(); } catch { }
            }
            else
            {
                try { StrategyBox.Focus(); } catch { }
            }
        }

        private Button NewTabButton(string text, int left, int top, int width, int height, Control parent)
        {
            CompactTextButton button = new CompactTextButton();
            button.Text = text;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.PillStyle = true;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.SetPalette(_palette);
            button.BackColor = _palette.BackgroundSub;
            button.Cursor = Cursors.Hand;
            button.UseMnemonic = false;
            return button;
        }

        private void StyleTab(Button button, bool selected)
        {
            CompactTextButton tab = button as CompactTextButton;
            if (tab == null) return;
            tab.PillFill = selected ? _palette.Card : _palette.BackgroundSub;
            tab.PillInk = selected ? _palette.Text : _palette.Muted;
            tab.Font = UiTheme.Font(11.2f, selected ? FontStyle.Bold : FontStyle.Regular);
            tab.Invalidate();
        }

        private static void ApplyRoundRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;
            using (GraphicsPath path = UiDraw.RoundRect(new RectangleF(0, 0, control.Width, control.Height), radius))
            {
                Region old = control.Region;
                control.Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        private Color InputBackground()
        {
            return _palette.Card;
        }

        private decimal ClampDecimal(decimal value, decimal min, decimal max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private Label NewLabel(string text, int left, int top, int width, int height, Font font, Color color, ContentAlignment align)
        {
            Label label = new Label();
            label.Text = text;
            label.Left = left; label.Top = top; label.Width = width; label.Height = height;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.UseMnemonic = false;
            label.TextAlign = align;
            return label;
        }

        private NumericUpDown NewDecimalBox(int left, int top, int width, decimal min, decimal max, decimal increment)
        {
            NumericUpDown box = new NumericUpDown();
            box.Left = left; box.Top = top; box.Width = width;
            box.Minimum = min; box.Maximum = max; box.Increment = increment;
            box.DecimalPlaces = 1;
            box.Font = UiTheme.Font(10f, FontStyle.Regular);
            box.BackColor = InputBackground();
            box.ForeColor = _palette.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        private NumericUpDown NewIntBox(int left, int top, int width, decimal min, decimal max)
        {
            NumericUpDown box = new NumericUpDown();
            box.Left = left; box.Top = top; box.Width = width;
            box.Minimum = min; box.Maximum = max; box.DecimalPlaces = 0; box.Increment = 1m;
            box.Font = UiTheme.Font(10f, FontStyle.Regular);
            box.BackColor = InputBackground();
            box.ForeColor = _palette.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        private Button NewPrimaryButton(string text, int left, int top, int width, int height)
        {
            return NewPillButton(text, left, top, width, height, UiButtonKind.Primary, 11.2f);
        }

        private Button NewSecondaryButton(string text, int left, int top, int width, int height)
        {
            return NewPillButton(text, left, top, width, height, UiButtonKind.Secondary, 10.6f);
        }

        private Button NewDangerButton(string text, int left, int top, int width, int height)
        {
            return NewPillButton(text, left, top, width, height, UiButtonKind.DangerOutline, 10.6f);
        }

        private Button NewPillButton(string text, int left, int top, int width, int height, UiButtonKind kind, float textSize)
        {
            UiPillButton button = new UiPillButton();
            button.Kind = kind;
            button.Text = text;
            button.TextSize = textSize;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.Text;
            return button;
        }

        private static Button NewButton(string text, int left, int top, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.UseMnemonic = false;
            return button;
        }
    }
}
