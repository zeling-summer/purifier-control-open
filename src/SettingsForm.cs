using System;
using System.Collections.Generic;
using System.Drawing;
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
        private bool _loadingAdvanced;
        private int _activeTab;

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
        internal CheckBox ShutdownPowerOffBox { get; private set; }
        internal NumericUpDown RetryIntervalBox { get; private set; }
        internal NumericUpDown LogKeepDaysBox { get; private set; }
        internal Button SaveButton { get; private set; }
        internal Button CloseButton { get; private set; }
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
            ClientSize = new Size(620, 568);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);

            ConnectionTabButton = NewTabButton("连接", 24);
            ConnectionTabButton.Click += delegate { ShowTab(0); };
            Controls.Add(ConnectionTabButton);

            AdvancedTabButton = NewTabButton("高级设置", 162);
            AdvancedTabButton.Click += delegate { ShowTab(1); };
            Controls.Add(AdvancedTabButton);

            Panel divider = new Panel();
            divider.Left = 24; divider.Top = 62; divider.Width = 572; divider.Height = 1;
            divider.BackColor = _palette.Line;
            Controls.Add(divider);

            ConnectionPanel = new Panel();
            ConnectionPanel.Left = 24; ConnectionPanel.Top = 74; ConnectionPanel.Width = 572; ConnectionPanel.Height = 420;
            ConnectionPanel.BackColor = _palette.Background;
            Controls.Add(ConnectionPanel);
            BuildConnectionPanel();

            AdvancedPanel = new Panel();
            AdvancedPanel.Left = 24; AdvancedPanel.Top = 74; AdvancedPanel.Width = 572; AdvancedPanel.Height = 420;
            AdvancedPanel.BackColor = _palette.Background;
            Controls.Add(AdvancedPanel);
            BuildAdvancedPanel();

            SaveButton = NewPrimaryButton("保存", 396, 512, 96, 38);
            SaveButton.AccessibleName = "保存高级设置";
            SaveButton.Click += delegate { SaveAdvancedSettings(); };
            Controls.Add(SaveButton);

            CloseButton = NewSecondaryButton("关闭", 504, 512, 92, 38);
            CloseButton.AccessibleName = "关闭设置";
            CloseButton.DialogResult = DialogResult.Cancel;
            Controls.Add(CloseButton);

            CancelButton = CloseButton;
            ConnectionTabButton.TabIndex = 0;
            AdvancedTabButton.TabIndex = 1;
            SaveButton.TabIndex = 20;
            CloseButton.TabIndex = 21;
        }

        private void BuildConnectionPanel()
        {
            int width = ConnectionPanel.Width;
            ConnectionPanel.Controls.Add(NewLabel("设备连接", 0, 0, width, 28,
                UiTheme.Font(17f, FontStyle.Bold), _palette.Text, ContentAlignment.MiddleLeft));

            ConnectionSummaryLabel = NewLabel("", 0, 40, width, 58,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Text, ContentAlignment.TopLeft);
            ConnectionPanel.Controls.Add(ConnectionSummaryLabel);

            TestConnectionButton = NewSecondaryButton("测试当前连接", 0, 114, 138, 38);
            TestConnectionButton.AccessibleName = "测试当前设备连接";
            TestConnectionButton.Click += delegate { BeginTestConnection(); };
            ConnectionPanel.Controls.Add(TestConnectionButton);

            ChangeDeviceButton = NewSecondaryButton("更换设备", 150, 114, 138, 38);
            ChangeDeviceButton.AccessibleName = "更换或连接设备";
            ChangeDeviceButton.Click += delegate { ChangeDevice(); };
            ConnectionPanel.Controls.Add(ChangeDeviceButton);

            UnbindButton = NewDangerButton("解除绑定", 300, 114, 138, 38);
            UnbindButton.AccessibleName = "解除本机设备绑定";
            UnbindButton.Click += delegate { ConfirmDetach(); };
            ConnectionPanel.Controls.Add(UnbindButton);

            ConnectionStatusLabel = NewLabel(
                "测试连接会实际读取一次设备状态。解除绑定只影响本机保存的数据。",
                0, 166, width, 52, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft);
            ConnectionStatusLabel.AccessibleRole = AccessibleRole.StaticText;
            ConnectionPanel.Controls.Add(ConnectionStatusLabel);

            Panel line = new Panel();
            line.Left = 0; line.Top = 238; line.Width = width; line.Height = 1;
            line.BackColor = _palette.Line;
            ConnectionPanel.Controls.Add(line);

            string help =
                "更换设备会打开连接向导。只有新连接测试成功并保存后，才会替换当前绑定。\r\n" +
                "解除绑定只删除本机保存的连接数据，不会把设备从米家 App 中移除。\r\n" +
                "本程序不收集小米账号或密码，也不提供在线账号二维码授权。\r\n\r\n" +
                "连接数据使用 Windows 当前用户加密保存；地址和令牌不会写入日志。";
            ConnectionPanel.Controls.Add(NewLabel(help, 0, 252, width, 128,
                UiTheme.Font(11f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft));

            TestConnectionButton.TabIndex = 0;
            ChangeDeviceButton.TabIndex = 1;
            UnbindButton.TabIndex = 2;
        }

        private void BuildAdvancedPanel()
        {
            int width = AdvancedPanel.Width;
            AdvancedPanel.Controls.Add(NewLabel("高级设置", 0, 0, width, 28,
                UiTheme.Font(17f, FontStyle.Bold), _palette.Text, ContentAlignment.MiddleLeft));

            AdvancedPanel.Controls.Add(NewLabel("温控策略", 0, 42, 170, 24,
                UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text, ContentAlignment.MiddleLeft));
            StrategyBox = new ComboBox();
            StrategyBox.Left = 180; StrategyBox.Top = 38; StrategyBox.Width = 260;
            StrategyBox.DropDownStyle = ComboBoxStyle.DropDownList;
            StrategyBox.FlatStyle = FlatStyle.Flat;
            StrategyBox.Font = UiTheme.Font(11.5f, FontStyle.Regular);
            StrategyBox.BackColor = InputBackground();
            StrategyBox.ForeColor = _palette.Text;
            StrategyBox.AccessibleName = "温控策略";
            StrategyBox.SelectedIndexChanged += delegate { OnStrategyChanged(); };
            AdvancedPanel.Controls.Add(StrategyBox);

            AdvancedPanel.Controls.Add(NewLabel("温控策略变更需要重启程序后生效。阈值按当前选中的策略保存。",
                0, 74, width, 22, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted, ContentAlignment.MiddleLeft));

            AdvancedPanel.Controls.Add(NewLabel("升高阈值 (°C)", 0, 112, 170, 24,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            HighThresholdBox = NewDecimalBox(180, 108, 92, 0m, 120m, 0.5m);
            HighThresholdBox.AccessibleName = "升高阈值";
            AdvancedPanel.Controls.Add(HighThresholdBox);

            AdvancedPanel.Controls.Add(NewLabel("回落阈值 (°C)", 306, 112, 136, 24,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            LowThresholdBox = NewDecimalBox(446, 108, 92, 0m, 120m, 0.5m);
            LowThresholdBox.AccessibleName = "回落阈值";
            AdvancedPanel.Controls.Add(LowThresholdBox);

            ShutdownPowerOffBox = new CheckBox();
            ShutdownPowerOffBox.Left = 0; ShutdownPowerOffBox.Top = 154; ShutdownPowerOffBox.Width = width; ShutdownPowerOffBox.Height = 28;
            ShutdownPowerOffBox.Text = "Windows 关机时向净化器发送关闭命令";
            ShutdownPowerOffBox.Font = UiTheme.Font(11.5f, FontStyle.Regular);
            ShutdownPowerOffBox.ForeColor = _palette.Text;
            ShutdownPowerOffBox.BackColor = Color.Transparent;
            ShutdownPowerOffBox.UseVisualStyleBackColor = false;
            ShutdownPowerOffBox.AccessibleName = "Windows 关机时关闭净化器";
            AdvancedPanel.Controls.Add(ShutdownPowerOffBox);

            AdvancedPanel.Controls.Add(NewLabel("断线重连间隔（秒）", 0, 198, 240, 24,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            RetryIntervalBox = NewIntBox(300, 194, 100, 3m, 3600m);
            RetryIntervalBox.AccessibleName = "断线重连间隔秒数";
            AdvancedPanel.Controls.Add(RetryIntervalBox);

            AdvancedPanel.Controls.Add(NewLabel("日志保留天数（重启后生效）", 0, 238, 286, 24,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Text, ContentAlignment.MiddleLeft));
            LogKeepDaysBox = NewIntBox(300, 234, 100, 1m, 365m);
            LogKeepDaysBox.AccessibleName = "日志保留天数";
            AdvancedPanel.Controls.Add(LogKeepDaysBox);

            AdvancedStatusLabel = NewLabel("修改后点击“保存”。策略变更需重启程序。",
                0, 286, width, 52, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted, ContentAlignment.TopLeft);
            AdvancedStatusLabel.AccessibleRole = AccessibleRole.StaticText;
            AdvancedPanel.Controls.Add(AdvancedStatusLabel);

            StrategyBox.TabIndex = 0;
            HighThresholdBox.TabIndex = 1;
            LowThresholdBox.TabIndex = 2;
            ShutdownPowerOffBox.TabIndex = 3;
            RetryIntervalBox.TabIndex = 4;
            LogKeepDaysBox.TabIndex = 5;
        }

        private void LoadAdvancedSettings()
        {
            _loadingAdvanced = true;
            try
            {
                _strategies.Clear();
                _strategies.Add(new StrategyOption("temp", "智能温控（默认）"));
                _strategies.Add(new StrategyOption("temp2", "两态温控"));
                _strategies.Add(new StrategyOption("fan", "风扇桥接（本机 GCUBridge）"));
                _strategies.Add(new StrategyOption("tempLegacy", "经典两态（兼容）"));
                string current = (_cfg.GetStr("control.strategy", "temp") ?? "temp").Trim().ToLowerInvariant();
                StrategyBox.Items.Clear();
                int selected = -1;
                for (int i = 0; i < _strategies.Count; i++)
                {
                    StrategyBox.Items.Add(_strategies[i]);
                    if (string.Equals(_strategies[i].Value, current, StringComparison.OrdinalIgnoreCase)) selected = i;
                }
                if (selected < 0)
                {
                    StrategyOption custom = new StrategyOption(current, current + "（当前）");
                    _strategies.Add(custom);
                    StrategyBox.Items.Add(custom);
                    selected = StrategyBox.Items.Count - 1;
                }
                StrategyBox.SelectedIndex = selected;
                ShutdownPowerOffBox.Checked = _cfg.GetBool("lifecycle.powerOffAtShutdown", true);
                RetryIntervalBox.Value = ClampDecimal(_cfg.GetInt("lifecycle.retryIntervalSec", 30),
                    RetryIntervalBox.Minimum, RetryIntervalBox.Maximum);
                LogKeepDaysBox.Value = ClampDecimal(_cfg.GetInt("logging.keepDays", 14),
                    LogKeepDaysBox.Minimum, LogKeepDaysBox.Maximum);
                LoadThresholdsForSelectedStrategy();
            }
            finally { _loadingAdvanced = false; }
        }

        private void OnStrategyChanged()
        {
            if (_loadingAdvanced) return;
            LoadThresholdsForSelectedStrategy();
        }

        private void LoadThresholdsForSelectedStrategy()
        {
            StrategyOption option = StrategyBox.SelectedItem as StrategyOption;
            string strategy = option == null ? "temp" : option.Value;
            bool simple = strategy == "temp2" || strategy == "tempLegacy";
            double high = _cfg.GetNum(simple ? "control.tempOnC" : "control.stHighOnC", simple ? 68 : 72);
            double low = _cfg.GetNum(simple ? "control.tempOffC" : "control.stLowOnC", simple ? 64 : 66);
            HighThresholdBox.Value = ClampDecimal((decimal)high, HighThresholdBox.Minimum, HighThresholdBox.Maximum);
            LowThresholdBox.Value = ClampDecimal((decimal)low, LowThresholdBox.Minimum, LowThresholdBox.Maximum);
        }

        internal bool SaveAdvancedSettings()
        {
            StrategyOption option = StrategyBox.SelectedItem as StrategyOption;
            if (option == null) return false;
            decimal high = HighThresholdBox.Value;
            decimal low = LowThresholdBox.Value;
            if (high <= low)
            {
                SetAdvancedStatus("升高阈值必须大于回落阈值。", _palette.Error);
                return false;
            }
            bool simple = option.Value == "temp2" || option.Value == "tempLegacy";
            string oldStrategy = _cfg.GetStr("control.strategy", "temp");
            double oldTempOn = _cfg.GetNum("control.tempOnC", 68);
            double oldTempOff = _cfg.GetNum("control.tempOffC", 64);
            double oldStHigh = _cfg.GetNum("control.stHighOnC", 72);
            double oldStLow = _cfg.GetNum("control.stLowOnC", 66);
            bool oldPowerOff = _cfg.GetBool("lifecycle.powerOffAtShutdown", true);
            int oldRetry = _cfg.GetInt("lifecycle.retryIntervalSec", 30);
            int oldKeep = _cfg.GetInt("logging.keepDays", 14);
            try
            {
                _cfg.Set("control.strategy", option.Value);
                _cfg.Set(simple ? "control.tempOnC" : "control.stHighOnC", (double)high);
                _cfg.Set(simple ? "control.tempOffC" : "control.stLowOnC", (double)low);
                _cfg.Set("lifecycle.powerOffAtShutdown", ShutdownPowerOffBox.Checked);
                _cfg.Set("lifecycle.retryIntervalSec", (int)RetryIntervalBox.Value);
                _cfg.Set("logging.keepDays", (int)LogKeepDaysBox.Value);
                _cfg.Save();
            }
            catch
            {
                _cfg.Set("control.strategy", oldStrategy);
                _cfg.Set("control.tempOnC", oldTempOn);
                _cfg.Set("control.tempOffC", oldTempOff);
                _cfg.Set("control.stHighOnC", oldStHigh);
                _cfg.Set("control.stLowOnC", oldStLow);
                _cfg.Set("lifecycle.powerOffAtShutdown", oldPowerOff);
                _cfg.Set("lifecycle.retryIntervalSec", oldRetry);
                _cfg.Set("logging.keepDays", oldKeep);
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

        internal void BindConnection(DeviceConnection connection)
        {
            if (connection == null) throw new ArgumentNullException("connection");
            _credentials.Save(connection);
            _ctl.SetConnection(connection);
            RefreshConnectionState();
            SetConnectionStatus("连接已保存，正在连接设备。", _palette.StatusDot);
        }

        internal void DetachConnection()
        {
            _credentials.Delete();
            _ctl.SetConnection(null);
            RefreshConnectionState();
            SetConnectionStatus("已解除本机绑定。米家 App 中的设备不受影响。", _palette.Muted);
        }

        private void ConfirmDetach()
        {
            if (_ctl.Connection == null) return;
            DialogResult answer = MessageBox.Show(this,
                "解除绑定会删除本机保存的设备地址和令牌。\r\n米家 App 中的设备不会被移除，原程序也不受影响。\r\n\r\n确定解除绑定吗？",
                Program.ProductName, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
            try { DetachConnection(); }
            catch { SetConnectionStatus("无法删除本机连接数据。请检查用户数据目录权限后重试。", _palette.Error); }
        }

        private void ChangeDevice()
        {
            using (ConnectionWizardForm wizard = new ConnectionWizardForm(_tester, null))
            {
                if (wizard.ShowDialog(this) != DialogResult.OK || wizard.Connection == null) return;
                try { BindConnection(wizard.Connection); }
                catch { SetConnectionStatus("无法保存新连接。当前绑定没有被替换。", _palette.Error); }
            }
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
                    " · 状态：" + (online ? "在线" : "正在连接或离线");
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

        private Button NewTabButton(string text, int left)
        {
            Button button = NewButton(text, left, 20, 130, 36);
            button.Font = UiTheme.Font(11.5f, FontStyle.Regular);
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.Muted;
            button.FlatAppearance.BorderColor = _palette.Line;
            return button;
        }

        private void StyleTab(Button button, bool selected)
        {
            button.BackColor = selected
                ? (_palette.IsLight ? Color.White : Color.FromArgb(0x28, 0x28, 0x25))
                : _palette.Background;
            button.ForeColor = selected ? _palette.Text : _palette.Muted;
            button.Font = UiTheme.Font(11.5f, selected ? FontStyle.Bold : FontStyle.Regular);
            button.FlatAppearance.BorderColor = selected ? _palette.Line : _palette.Background;
        }

        private Color InputBackground()
        {
            return _palette.IsLight ? Color.White : Color.FromArgb(0x22, 0x22, 0x20);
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
            box.Font = UiTheme.Font(11.5f, FontStyle.Regular);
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
            box.Font = UiTheme.Font(11.5f, FontStyle.Regular);
            box.BackColor = InputBackground();
            box.ForeColor = _palette.Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        private Button NewPrimaryButton(string text, int left, int top, int width, int height)
        {
            Button button = NewButton(text, left, top, width, height);
            button.BackColor = _palette.IsLight ? Color.FromArgb(0x2E, 0x6F, 0x53) : _palette.StatusDot;
            button.ForeColor = _palette.IsLight ? Color.White : Color.FromArgb(0x10, 0x26, 0x1B);
            button.FlatAppearance.BorderColor = button.BackColor;
            button.FlatAppearance.MouseOverBackColor = _palette.IsLight ? Color.FromArgb(0x25, 0x5C, 0x45) : Color.FromArgb(0x8C, 0xC5, 0xA5);
            button.FlatAppearance.MouseDownBackColor = _palette.IsLight ? Color.FromArgb(0x1E, 0x4C, 0x39) : Color.FromArgb(0x68, 0xA4, 0x83);
            button.Font = UiTheme.Font(11.5f, FontStyle.Bold);
            return button;
        }

        private Button NewSecondaryButton(string text, int left, int top, int width, int height)
        {
            Button button = NewButton(text, left, top, width, height);
            button.BackColor = _palette.IsLight ? Color.FromArgb(0xEF, 0xED, 0xE7) : Color.FromArgb(0x2C, 0x2C, 0x29);
            button.ForeColor = _palette.Text;
            button.FlatAppearance.BorderColor = _palette.Line;
            button.FlatAppearance.MouseOverBackColor = _palette.IsLight ? Color.FromArgb(0xE6, 0xE3, 0xDB) : Color.FromArgb(0x36, 0x36, 0x32);
            button.FlatAppearance.MouseDownBackColor = _palette.IsLight ? Color.FromArgb(0xDC, 0xD8, 0xCF) : Color.FromArgb(0x40, 0x40, 0x3B);
            button.Font = UiTheme.Font(11.2f, FontStyle.Regular);
            return button;
        }

        private Button NewDangerButton(string text, int left, int top, int width, int height)
        {
            Button button = NewSecondaryButton(text, left, top, width, height);
            button.ForeColor = _palette.Error;
            button.FlatAppearance.MouseOverBackColor = _palette.IsLight ? Color.FromArgb(0xE8, 0xD6, 0xD2) : Color.FromArgb(0x3D, 0x2A, 0x27);
            button.Font = UiTheme.Font(11.2f, FontStyle.Bold);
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
