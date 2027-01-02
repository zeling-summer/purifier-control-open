using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    internal enum ConnectionWizardMode
    {
        Scan = 0,
        Manual = 1
    }

    public sealed class ConnectionWizardForm : Form
    {
        private readonly ConnectionTester _tester;
        private readonly UiCompactPalette _palette;
        private readonly Func<int, List<DiscoveryCandidate>> _discover;
        private readonly List<Control> _manualControls = new List<Control>();
        private bool _busy;
        private bool _discovering;
        private bool _scanVerifying;
        private bool _suppressCandidateAddressFill;
        private int _verifyGeneration;
        private bool _closing;
        private ConnectionWizardMode _mode = ConnectionWizardMode.Scan;

        internal ConnectionWizardMode Mode { get { return _mode; } }
        internal XiaomiScanPanel ScanPanel { get; private set; }
        internal Label HeaderTitleLabel { get; private set; }
        internal Label HeaderSubtitleLabel { get; private set; }
        internal ListBox DeviceList { get; private set; }
        internal Button RescanButton { get; private set; }
        internal Label DiscoveryStatusLabel { get; private set; }
        internal TextBox AddressBox { get; private set; }
        internal TextBox TokenBox { get; private set; }
        internal Label AddressErrorLabel { get; private set; }
        internal Label TokenErrorLabel { get; private set; }
        internal Label StatusLabel { get; private set; }
        internal Button TokenHelpButton { get; private set; }
        internal CheckBox RememberCheckBox { get; private set; }
        internal Button ModeSwitchButton { get; private set; }
        internal Button ConnectButton { get; private set; }
        internal Button LaterButton { get; private set; }
        public DeviceConnection Connection { get; private set; }
        public bool RememberConnection { get { return RememberCheckBox != null && RememberCheckBox.Checked; } }
        public string InitialNotice { get; set; }

        public ConnectionWizardForm()
            : this(new ConnectionTester(), null)
        {
        }

        public ConnectionWizardForm(ConnectionTester tester, string initialNotice)
            : this(tester, initialNotice, UiCompactPalette.Current(), LanDiscovery.Discover, null)
        {
        }

        internal ConnectionWizardForm(ConnectionTester tester, string initialNotice, UiCompactPalette palette)
            : this(tester, initialNotice, palette, LanDiscovery.Discover, null)
        {
        }

        internal ConnectionWizardForm(ConnectionTester tester, string initialNotice, UiCompactPalette palette,
            Func<int, List<DiscoveryCandidate>> discover)
            : this(tester, initialNotice, palette, discover, null)
        {
        }

        internal ConnectionWizardForm(ConnectionTester tester, string initialNotice, UiCompactPalette palette,
            Func<int, List<DiscoveryCandidate>> discover, IXiaomiImportService scanService)
        {
            _tester = tester ?? new ConnectionTester();
            _palette = palette ?? UiCompactPalette.Current();
            _discover = discover ?? delegate { return new List<DiscoveryCandidate>(); };
            InitialNotice = initialNotice;
            BuildUi(scanService);
            Shown += delegate
            {
                if (_mode == ConnectionWizardMode.Scan)
                {
                    ScanPanel.BeginImport();
                    if (ScanPanel.CanFocus) ActiveControl = ScanPanel; else if (LaterButton.CanFocus) ActiveControl = LaterButton;
                }
                else
                {
                    BeginDiscovery();
                    if (AddressBox.Text.Length == 0) DeviceList.Focus(); else TokenBox.Focus();
                }
            };
            FormClosing += delegate
            {
                _closing = true;
                _verifyGeneration++;
                if (ScanPanel != null) { try { ScanPanel.Cancel(); } catch { } }
            };
        }

        private void BuildUi(IXiaomiImportService scanService)
        {
            Text = Program.ProductName + " · 连接设备";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = true;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(580, 666);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);
            KeyPreview = true;

            int left = 32;
            int width = 516;

            HeaderTitleLabel = NewLabel("扫码连接净化器", left, 20, width, 34, UiTheme.Font(22f, FontStyle.Bold), _palette.Text);
            HeaderSubtitleLabel = NewLabel("用米家 App 扫码，选择净化器后验证并连接。",
                left, 56, width, 36, UiTheme.Font(12f, FontStyle.Regular), _palette.Muted);
            Controls.Add(HeaderTitleLabel);
            Controls.Add(HeaderSubtitleLabel);

            Panel divider = new Panel();
            divider.Left = left; divider.Top = 100; divider.Width = width; divider.Height = 1;
            divider.BackColor = _palette.Line;
            Controls.Add(divider);

            // 手动令牌页面：完整保留原有发现、地址、令牌与帮助能力，只在手动模式显示。
            AddManual(NewLabel("局域网设备", left, 110, width, 22, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            RescanButton = AddManual(NewSecondaryButton("重新扫描", left + width - 116, 106, 116, 28));
            RescanButton.TabIndex = 2;
            RescanButton.AccessibleName = "重新扫描局域网设备";
            RescanButton.Click += delegate { BeginDiscovery(); };

            DeviceList = AddManual(new ListBox());
            DeviceList.Left = left; DeviceList.Top = 140; DeviceList.Width = width; DeviceList.Height = 62;
            DeviceList.Font = UiTheme.Font(11.5f, FontStyle.Regular);
            DeviceList.ForeColor = _palette.Text;
            DeviceList.BackColor = InputBackground();
            DeviceList.BorderStyle = BorderStyle.FixedSingle;
            DeviceList.IntegralHeight = false;
            DeviceList.SelectionMode = SelectionMode.One;
            DeviceList.DrawMode = DrawMode.OwnerDrawFixed;
            DeviceList.ItemHeight = 28;
            DeviceList.DrawItem += DeviceListDrawItem;
            DeviceList.TabIndex = 1;
            DeviceList.AccessibleName = "发现的局域网设备";
            DeviceList.AccessibleDescription = "选择一台设备后自动填写地址，也可以手动修改下方地址";
            DeviceList.SelectedIndexChanged += delegate
            {
                if (_suppressCandidateAddressFill) return;
                DiscoveryCandidate candidate = DeviceList.SelectedItem as DiscoveryCandidate;
                if (candidate != null) AddressBox.Text = candidate.Address;
            };

            DiscoveryStatusLabel = AddManual(NewLabel("", left, 206, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));
            DiscoveryStatusLabel.AccessibleRole = AccessibleRole.StaticText;

            AddManual(NewLabel("设备地址", left, 232, width, 20, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            AddressBox = AddManual(NewTextBox(left, 254, width));
            AddressBox.TabIndex = 3;
            AddressBox.AccessibleName = "设备地址";
            AddressBox.AccessibleDescription = "净化器在同一局域网中的 IPv4 地址，可手动填写";
            AddressBox.TextChanged += delegate { OnFieldEdited(AddressErrorLabel); };
            AddressBox.Leave += delegate { ValidateAddressField(); };

            AddManual(NewLabel("从上方选择设备，或在此手动填写 IPv4 地址。发现不到时仍可继续连接。",
                left, 288, width, 20, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));
            AddressErrorLabel = AddManual(NewLabel("", left, 308, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Error));
            AddressErrorLabel.Visible = false;

            AddManual(NewLabel("设备令牌", left, 336, width - 172, 20, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            TokenHelpButton = AddManual(NewLinkButton("如何获取地址和令牌？", left + width - 164, 331, 164, 26));
            TokenHelpButton.TabIndex = 4;
            TokenHelpButton.AccessibleName = "查看获取设备地址和令牌的步骤";
            TokenHelpButton.Click += delegate { ShowConnectionGuide(); };
            TokenBox = AddManual(NewTextBox(left, 358, width));
            TokenBox.TabIndex = 5;
            TokenBox.UseSystemPasswordChar = true;
            TokenBox.MaxLength = 64;
            TokenBox.ShortcutsEnabled = true;
            TokenBox.AccessibleName = "设备令牌";
            TokenBox.AccessibleDescription = "32 个十六进制字符的兼容设备令牌，不是小米账号密码";
            TokenBox.TextChanged += delegate { OnFieldEdited(TokenErrorLabel); };
            TokenBox.Leave += delegate { ValidateTokenField(); };
            TokenBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                bool copyOrCut = (e.Control && (e.KeyCode == Keys.C || e.KeyCode == Keys.X || e.KeyCode == Keys.Insert)) ||
                                 (e.Shift && e.KeyCode == Keys.Delete);
                if (copyOrCut) { e.Handled = true; e.SuppressKeyPress = true; }
            };
            ContextMenuStrip tokenMenu = new ContextMenuStrip();
            ToolStripMenuItem pasteItem = new ToolStripMenuItem("粘贴");
            pasteItem.Click += delegate { try { if (Clipboard.ContainsText()) TokenBox.Paste(); } catch { } };
            ToolStripMenuItem selectAllItem = new ToolStripMenuItem("全选");
            selectAllItem.Click += delegate { TokenBox.SelectAll(); };
            tokenMenu.Items.Add(pasteItem);
            tokenMenu.Items.Add(selectAllItem);
            TokenBox.ContextMenuStrip = tokenMenu;
            TokenBox.Disposed += delegate { tokenMenu.Dispose(); };

            AddManual(NewLabel("32 个十六进制字符，只需录入一次，不是小米账号密码。\r\n令牌仅保存在本机，并由 Windows 当前用户加密保护。",
                left, 392, width, 38, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));
            TokenErrorLabel = AddManual(NewLabel("", left, 430, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Error));
            TokenErrorLabel.Visible = false;
            // 扫码页面：默认主界面，独立滚动/取消/清理状态。
            ScanPanel = scanService == null ? new XiaomiScanPanel(_palette) : new XiaomiScanPanel(_palette, scanService);
            ScanPanel.Left = left; ScanPanel.Top = 110; ScanPanel.Width = width; ScanPanel.Height = 364;
            ScanPanel.TabIndex = 0;
            ScanPanel.StateChanged += delegate { OnScanStateChanged(); };
            ScanPanel.StatusChanged += delegate(string text, Color color, bool alert)
            {
                if (_mode == ConnectionWizardMode.Scan && !_closing) SetStatus(text, color, alert);
            };
            ScanPanel.VerifyRequested += delegate(XiaomiImportDevice device)
            {
                if (_mode == ConnectionWizardMode.Scan) BeginScanVerification(device);
            };
            Controls.Add(ScanPanel);

            Controls.Add(NewLabel("测试成功前不保存；扫码导入不保存账号会话，仍需完成本地测试。",
                left, 480, width, 20, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));

            RememberCheckBox = new CheckBox();
            RememberCheckBox.Left = left; RememberCheckBox.Top = 504; RememberCheckBox.Width = width; RememberCheckBox.Height = 24;
            RememberCheckBox.Text = "在本机记住此连接（Windows 当前用户加密）";
            RememberCheckBox.Checked = true;
            RememberCheckBox.Font = UiTheme.Font(10.5f, FontStyle.Regular);
            RememberCheckBox.ForeColor = _palette.Text;
            RememberCheckBox.BackColor = Color.Transparent;
            RememberCheckBox.UseVisualStyleBackColor = false;
            RememberCheckBox.UseMnemonic = false;
            RememberCheckBox.AccessibleName = "在本机记住此连接";
            RememberCheckBox.AccessibleDescription = "勾选时使用 Windows DPAPI 保存连接；取消后仅本次运行有效";
            RememberCheckBox.TabIndex = 6;
            Controls.Add(RememberCheckBox);

            StatusLabel = NewLabel("", left, 530, width, 46, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted);
            StatusLabel.AccessibleName = "连接状态";
            StatusLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(StatusLabel);

            Panel footerLine = new Panel();
            footerLine.Left = left; footerLine.Top = 582; footerLine.Width = width; footerLine.Height = 1;
            footerLine.BackColor = _palette.Line;
            Controls.Add(footerLine);

            ModeSwitchButton = NewSecondaryButton("使用设备令牌手动连接", left, 596, 188, 40);
            ModeSwitchButton.TabIndex = 7;
            ModeSwitchButton.AccessibleName = "使用设备令牌手动连接";
            ModeSwitchButton.Click += delegate { OnModeSwitch(); };
            Controls.Add(ModeSwitchButton);

            LaterButton = NewSecondaryButton("稍后设置", 230, 596, 120, 40);
            LaterButton.TabIndex = 8;
            LaterButton.DialogResult = DialogResult.Cancel;
            LaterButton.AccessibleName = "稍后设置";
            Controls.Add(LaterButton);

            ConnectButton = NewPrimaryButton("验证并连接", 368, 596, 180, 40);
            ConnectButton.TabIndex = 9;
            ConnectButton.AccessibleName = "验证并连接";
            ConnectButton.Click += delegate { OnPrimaryClicked(); };
            Controls.Add(ConnectButton);

            AcceptButton = ConnectButton;
            CancelButton = LaterButton;

            UpdateModeUi();
        }

        private T AddManual<T>(T control) where T : Control
        {
            _manualControls.Add(control);
            Controls.Add(control);
            return control;
        }

        private void UpdateModeUi()
        {
            bool scan = _mode == ConnectionWizardMode.Scan;
            ScanPanel.Visible = scan;
            for (int i = 0; i < _manualControls.Count; i++) _manualControls[i].Visible = !scan;
            HeaderTitleLabel.Text = scan ? "扫码连接净化器" : "手动连接净化器";
            if (!string.IsNullOrEmpty(InitialNotice))
            {
                HeaderSubtitleLabel.Text = InitialNotice;
                HeaderSubtitleLabel.ForeColor = _palette.Error;
            }
            else
            {
                HeaderSubtitleLabel.Text = scan ? "用米家 App 扫码，选择净化器后验证并连接。" : "使用局域网地址和 32 位设备令牌连接。";
                HeaderSubtitleLabel.ForeColor = _palette.Muted;
            }
            ModeSwitchButton.Text = scan ? "使用设备令牌手动连接" : "返回扫码登录";
            ModeSwitchButton.AccessibleName = scan ? "使用设备令牌手动连接" : "返回米家账号扫码登录";
            UpdateStatusAlignment();
            SyncPrimaryAction();
        }

        private void OnScanStateChanged()
        {
            if (_closing || IsDisposed) return;
            UpdateStatusAlignment();
            SyncPrimaryAction();
            if (_mode != ConnectionWizardMode.Scan || _scanVerifying || !Visible) return;
            XiaomiImportUiState state = ScanPanel.UiState;
            if ((state == XiaomiImportUiState.WaitingForScan || state == XiaomiImportUiState.Expired ||
                 state == XiaomiImportUiState.Error || state == XiaomiImportUiState.Empty) &&
                ConnectButton.CanFocus && (ActiveControl == null || ActiveControl == LaterButton || ActiveControl == ModeSwitchButton || ActiveControl == ScanPanel))
                ActiveControl = ConnectButton;
        }

        private void SyncPrimaryAction()
        {
            if (ConnectButton == null) return;
            UiPillButton pill = ConnectButton as UiPillButton;
            if (_mode == ConnectionWizardMode.Scan)
            {
                if (_scanVerifying)
                {
                    ConnectButton.Text = "正在验证连接…";
                    ConnectButton.Enabled = false;
                    ConnectButton.AccessibleName = "正在验证连接";
                    SetButtonKind(pill, UiButtonKind.Primary);
                }
                else
                {
                    ConnectButton.Text = ScanPanel.PrimaryActionText;
                    ConnectButton.Enabled = ScanPanel.PrimaryActionEnabled;
                    ConnectButton.AccessibleName = ScanPanel.PrimaryActionText;
                    SetButtonKind(pill, ScanPanel.PrimaryActionIsPrimary ? UiButtonKind.Primary : UiButtonKind.Secondary);
                }
            }
            else
            {
                ConnectButton.Text = _busy ? "正在测试连接…" : "测试并连接";
                ConnectButton.Enabled = !_busy;
                ConnectButton.AccessibleName = ConnectButton.Text;
                SetButtonKind(pill, UiButtonKind.Primary);
            }
            if (ModeSwitchButton != null) ModeSwitchButton.Enabled = !_scanVerifying && !_busy && !_discovering;
            if (RememberCheckBox != null) RememberCheckBox.Enabled = !_scanVerifying && !_busy;
        }

        private static void SetButtonKind(UiPillButton pill, UiButtonKind kind)
        {
            if (pill == null || pill.Kind == kind) return;
            pill.Kind = kind;
            pill.Invalidate();
        }

        private void OnPrimaryClicked()
        {
            if (_mode == ConnectionWizardMode.Scan)
            {
                if (!_scanVerifying && ScanPanel.PrimaryActionEnabled) ScanPanel.PerformPrimaryAction();
            }
            else
            {
                BeginConnectionTest();
            }
        }

        private void OnModeSwitch()
        {
            if (_scanVerifying || _busy || _discovering) return;
            if (_mode == ConnectionWizardMode.Scan) SwitchToManualMode();
            else SwitchToScanMode();
        }

        internal void SwitchToManualMode()
        {
            if (_scanVerifying) return;
            XiaomiImportDevice selected = ScanPanel.SelectedDevice;
            ScanPanel.Cancel();
            _mode = ConnectionWizardMode.Manual;
            UpdateModeUi();
            SetError(AddressErrorLabel, "");
            SetError(TokenErrorLabel, "");
            if (selected != null && PrefillManualConnection(selected))
                SetStatus("已带入扫码设备，可修改地址或令牌后测试并连接。", _palette.Muted, false);
            else
                SetStatus("", _palette.Muted, false);
            BeginDiscovery();
            if (AddressBox.Text.Length == 0) AddressBox.Focus(); else ConnectButton.Focus();
        }

        internal void SwitchToScanMode()
        {
            if (_busy || _discovering || _scanVerifying) return;
            _mode = ConnectionWizardMode.Scan;
            UpdateModeUi();
            SetStatus("", _palette.Muted, false);
            ScanPanel.BeginImport();
            if (ModeSwitchButton.CanFocus) ActiveControl = ModeSwitchButton;
        }

        internal bool PrefillManualConnection(XiaomiImportDevice device)
        {
            if (device == null || !device.HasValidConnectionInfo) return false;
            AddressBox.Text = device.Address;
            TokenBox.Text = device.Token;
            SetError(AddressErrorLabel, "");
            SetError(TokenErrorLabel, "");
            return true;
        }

        private void BeginScanVerification(XiaomiImportDevice device)
        {
            if (_closing || _scanVerifying || device == null || !device.HasValidConnectionInfo) return;
            int generation = ++_verifyGeneration;
            _scanVerifying = true;
            ScanPanel.Enabled = false;
            UseWaitCursor = true;
            SyncPrimaryAction();
            SetStatus("正在验证本地连接…", _palette.Muted, false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                ConnectionTestResult result = TestConnectionOnce(device.Address, device.Token);
                PostToUi(delegate
                {
                    if (_closing || IsDisposed || generation != _verifyGeneration) return;
                    FinishScanVerification(result);
                });
            });
        }

        private void FinishScanVerification(ConnectionTestResult result)
        {
            _scanVerifying = false;
            ScanPanel.Enabled = true;
            UseWaitCursor = false;
            if (FinishSuccessfulConnection(result)) return;
            SyncPrimaryAction();
            ScanPanel.ShowVerificationFailure(ScanVerificationFailureMessage(result));
            if (ConnectButton.CanFocus) ConnectButton.Focus();
        }

        private static string ScanVerificationFailureMessage(ConnectionTestResult result)
        {
            if (result == null) return "本地连接测试失败，请重试或切换手动连接。";
            if (result.FailureKind == ConnectionTestFailureKind.UnsupportedModel) return result.Message;
            if (result.FailureKind == ConnectionTestFailureKind.Token || result.FailureKind == ConnectionTestFailureKind.TokenRejected)
                return "设备拒绝了该令牌或协议不兼容。请重试，或切换手动连接核对。";
            if (result.FailureKind == ConnectionTestFailureKind.Timeout)
                return "读取状态超时。请确认设备在线后重试，或切换手动连接。";
            if (result.FailureKind == ConnectionTestFailureKind.Address)
                return "设备地址无效。请重试，或切换手动连接检查地址。";
            return "设备无响应或无法连接。请确认同一局域网和 UDP 54321，或切换手动连接。";
        }
        internal void BeginDiscovery()
        {
            if (_closing || _discovering || _busy) return;
            _discovering = true;
            UpdateDiscoveryControls();
            SetDiscoveryStatus("正在查找局域网设备…", _palette.Muted);
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<DiscoveryCandidate> found;
                try { found = _discover(1500); }
                catch { found = new List<DiscoveryCandidate>(); }
                if (found == null) found = new List<DiscoveryCandidate>();
                PostToUi(delegate { FinishDiscovery(found); });
            });
        }

        private void FinishDiscovery(List<DiscoveryCandidate> found)
        {
            if (_closing || IsDisposed) return;
            _discovering = false;
            UpdateDiscoveryControls();
            ApplyDiscoveryResults(found);
        }

        internal void ApplyDiscoveryResults(List<DiscoveryCandidate> candidates)
        {
            bool hadAddress = (AddressBox.Text ?? "").Trim().Length > 0;
            string currentAddress = (AddressBox.Text ?? "").Trim();
            DeviceList.BeginUpdate();
            try
            {
                DeviceList.Items.Clear();
                if (candidates != null)
                {
                    for (int i = 0; i < candidates.Count; i++)
                        if (candidates[i] != null) DeviceList.Items.Add(candidates[i]);
                }
                DeviceList.SelectedIndex = -1;
                if (DeviceList.Items.Count > 0)
                {
                    int target = -1;
                    if (!hadAddress) target = 0;
                    else
                    {
                        for (int i = 0; i < DeviceList.Items.Count; i++)
                        {
                            DiscoveryCandidate candidate = DeviceList.Items[i] as DiscoveryCandidate;
                            if (candidate != null && string.Equals(candidate.Address, currentAddress, StringComparison.OrdinalIgnoreCase))
                            {
                                target = i;
                                break;
                            }
                        }
                    }
                    if (target >= 0)
                    {
                        _suppressCandidateAddressFill = true;
                        try { DeviceList.SelectedIndex = target; }
                        finally { _suppressCandidateAddressFill = false; }
                    }
                }
            }
            finally { DeviceList.EndUpdate(); }

            if (DeviceList.Items.Count > 0)
            {
                if (!hadAddress && DeviceList.SelectedItem != null)
                    AddressBox.Text = ((DiscoveryCandidate)DeviceList.SelectedItem).Address;
                SetDiscoveryStatus("发现 " + DeviceList.Items.Count + " 台局域网设备。选择一项，或手动修改地址。", _palette.Text);
            }
            else
            {
                SetDiscoveryStatus("未自动发现设备。可点“重新扫描”，或在下方手动填写地址。", _palette.Muted);
                if (Visible && (AddressBox.Text ?? "").Trim().Length == 0) AddressBox.Focus();
            }
        }

        internal ConnectionGuideForm CreateConnectionGuide()
        {
            return new ConnectionGuideForm(_palette);
        }

        private void ShowConnectionGuide()
        {
            Hide();
            try
            {
                using (ConnectionGuideForm guide = CreateConnectionGuide())
                    UiNative.ShowDialog(guide, Owner);
            }
            finally { Show(); }
        }

        internal bool PrepareTest(out string address, out string token)
        {
            address = (AddressBox.Text ?? "").Trim();
            token = (TokenBox.Text ?? "").Trim();
            bool ok = true;
            if (!DeviceConnection.IsValidIPv4(address))
            {
                SetError(AddressErrorLabel, "请输入有效的 IPv4 地址，例如 192.168.1.20。");
                ok = false;
            }
            else SetError(AddressErrorLabel, "");

            if (!DeviceConnection.IsValidToken(token))
            {
                SetError(TokenErrorLabel, "设备令牌必须是 32 个十六进制字符。");
                ok = false;
            }
            else SetError(TokenErrorLabel, "");

            if (!ok)
            {
                if (!DeviceConnection.IsValidIPv4(address)) AddressBox.Focus();
                else TokenBox.Focus();
                SetStatus("请先修正上面标出的内容。", _palette.Error, true);
            }
            return ok;
        }

        internal void BeginConnectionTest()
        {
            if (_closing || _busy) return;
            string address;
            string token;
            if (!PrepareTest(out address, out token)) return;
            SetBusy(true);
            SetStatus("正在连接设备并读取状态…", _palette.Muted, false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                ConnectionTestResult result = TestConnectionOnce(address, token);
                PostToUi(delegate { FinishTest(result); });
            });
        }

        private ConnectionTestResult TestConnectionOnce(string address, string token)
        {
            try { return _tester.Test(address, token, 1200); }
            catch { return ConnectionTestResult.Fail(ConnectionTestFailureKind.Device, "连接测试失败，请稍后重试。"); }
        }

        private bool FinishSuccessfulConnection(ConnectionTestResult result)
        {
            if (result == null || !result.Success || result.Connection == null) return false;
            Connection = result.Connection;
            SetStatus(RememberConnection ? "连接测试成功，正在保存。" : "连接测试成功，仅本次运行有效。", _palette.StatusDot, false);
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        private void FinishTest(ConnectionTestResult result)
        {
            if (_closing || IsDisposed) return;
            SetBusy(false);
            if (FinishSuccessfulConnection(result)) return;
            if (result == null) result = ConnectionTestResult.Fail(ConnectionTestFailureKind.Device, "连接测试失败，请稍后重试。");
            if (result.FailureKind == ConnectionTestFailureKind.Address)
            {
                SetError(AddressErrorLabel, result.Message);
                AddressBox.Focus();
            }
            else if (result.FailureKind == ConnectionTestFailureKind.Token || result.FailureKind == ConnectionTestFailureKind.TokenRejected)
            {
                SetError(TokenErrorLabel, result.Message);
                TokenBox.Focus();
                TokenBox.SelectAll();
            }
            else
            {
                SetStatus(result.Message, _palette.Error, true);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            AddressBox.Enabled = !busy;
            TokenBox.Enabled = !busy;
            TokenHelpButton.Enabled = !busy;
            UseWaitCursor = busy;
            UpdateDiscoveryControls();
        }

        private void UpdateDiscoveryControls()
        {
            bool enabled = !_busy && !_discovering;
            DeviceList.Enabled = enabled;
            RescanButton.Enabled = enabled;
            RescanButton.Text = _discovering ? "正在扫描…" : "重新扫描";
            SyncPrimaryAction();
        }

        private void OnFieldEdited(Label errorLabel)
        {
            SetError(errorLabel, "");
            if (_closing || _busy) return;
            if (AddressErrorLabel.Text.Length == 0 && TokenErrorLabel.Text.Length == 0 &&
                StatusLabel.ForeColor.ToArgb() == _palette.Error.ToArgb())
                SetStatus("", _palette.Muted, false);
        }

        private void ValidateAddressField()
        {
            string value = (AddressBox.Text ?? "").Trim();
            if (value.Length == 0) { SetError(AddressErrorLabel, ""); return; }
            if (!DeviceConnection.IsValidIPv4(value))
                SetError(AddressErrorLabel, "请输入有效的 IPv4 地址，例如 192.168.1.20。");
            else SetError(AddressErrorLabel, "");
        }

        private void ValidateTokenField()
        {
            string value = (TokenBox.Text ?? "").Trim();
            if (value.Length == 0) { SetError(TokenErrorLabel, ""); return; }
            if (!DeviceConnection.IsValidToken(value))
                SetError(TokenErrorLabel, "设备令牌必须是 32 个十六进制字符。");
            else SetError(TokenErrorLabel, "");
        }

        private void SetStatus(string text, Color color, bool alert)
        {
            StatusLabel.Text = text ?? "";
            StatusLabel.ForeColor = color;
            StatusLabel.AccessibleRole = alert ? AccessibleRole.Alert : AccessibleRole.StaticText;
            UpdateStatusAlignment();
        }

        private void UpdateStatusAlignment()
        {
            if (StatusLabel == null) return;
            bool centered = _mode == ConnectionWizardMode.Scan && ScanPanel != null && ScanPanel.UiState != XiaomiImportUiState.Ready;
            StatusLabel.TextAlign = centered ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
        }

        private void SetDiscoveryStatus(string text, Color color)
        {
            DiscoveryStatusLabel.Text = text ?? "";
            DiscoveryStatusLabel.ForeColor = color;
        }

        private static void SetError(Label label, string text)
        {
            if (label == null) return;
            label.Text = text ?? "";
            label.Visible = !string.IsNullOrEmpty(text);
        }

        private Color InputBackground()
        {
            return _palette.IsLight ? Color.White : Color.FromArgb(0x22, 0x22, 0x20);
        }

        private Label NewLabel(string text, int left, int top, int width, int height, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Left = left; label.Top = top; label.Width = width; label.Height = height;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.UseMnemonic = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private TextBox NewTextBox(int left, int top, int width)
        {
            TextBox box = new TextBox();
            box.Left = left; box.Top = top; box.Width = width; box.Height = 30;
            box.AutoSize = false;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = UiTheme.Font(12f, FontStyle.Regular);
            box.ForeColor = _palette.Text;
            box.BackColor = InputBackground();
            return box;
        }

        private Button NewPrimaryButton(string text, int left, int top, int width, int height)
        {
            UiPillButton button = new UiPillButton();
            button.Kind = UiButtonKind.Primary;
            button.Text = text;
            button.TextSize = 11f;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.Text;
            return button;
        }

        private Button NewSecondaryButton(string text, int left, int top, int width, int height)
        {
            UiPillButton button = new UiPillButton();
            button.Kind = UiButtonKind.Secondary;
            button.Text = text;
            button.TextSize = 10.6f;
            button.Left = left; button.Top = top; button.Width = width; button.Height = height;
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.Text;
            return button;
        }

        private Button NewLinkButton(string text, int left, int top, int width, int height)
        {
            Button button = NewButton(text, left, top, width, height);
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = _palette.Background;
            button.ForeColor = _palette.AccentText;
            button.Font = UiTheme.Font(10.4f, FontStyle.Bold);
            button.TextAlign = ContentAlignment.MiddleRight;
            return button;
        }

        private void DeviceListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Graphics g = e.Graphics;
            Rectangle r = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush fill = new SolidBrush(selected ? _palette.AccentSoft : _palette.Card))
                g.FillRectangle(fill, r);
            object item = DeviceList.Items[e.Index];
            string text = item == null ? "" : item.ToString();
            TextRenderer.DrawText(g, text, UiTheme.Font(11f, selected ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle(r.Left + 12, r.Top, Math.Max(10, r.Width - 84), r.Height),
                selected ? _palette.AccentText : _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (selected)
                TextRenderer.DrawText(g, "已选中", UiTheme.Font(9.2f, FontStyle.Bold),
                    new Rectangle(r.Right - 70, r.Top, 60, r.Height), _palette.AccentText,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            using (Pen line = new Pen(_palette.Line, 1f))
                g.DrawLine(line, r.Left + 8, r.Bottom - 1, r.Right - 8, r.Bottom - 1);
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

        private void PostToUi(Action action)
        {
            try
            {
                if (!_closing && !IsDisposed && IsHandleCreated) BeginInvoke(action);
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _closing = true;
                _verifyGeneration++;
                if (ScanPanel != null) { try { ScanPanel.Cancel(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }
}