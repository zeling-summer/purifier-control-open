using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    public sealed class ConnectionWizardForm : Form
    {
        private readonly ConnectionTester _tester;
        private readonly UiCompactPalette _palette;
        private readonly Func<int, List<DiscoveryCandidate>> _discover;
        private bool _busy;
        private bool _discovering;

        internal ListBox DeviceList { get; private set; }
        internal Button RescanButton { get; private set; }
        internal Button ImportButton { get; private set; }
        internal Label DiscoveryStatusLabel { get; private set; }
        internal TextBox AddressBox { get; private set; }
        internal TextBox TokenBox { get; private set; }
        internal Label AddressErrorLabel { get; private set; }
        internal Label TokenErrorLabel { get; private set; }
        internal Label StatusLabel { get; private set; }
        internal Button TokenHelpButton { get; private set; }
        internal CheckBox RememberCheckBox { get; private set; }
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
            : this(tester, initialNotice, UiCompactPalette.Current(), LanDiscovery.Discover)
        {
        }

        internal ConnectionWizardForm(ConnectionTester tester, string initialNotice, UiCompactPalette palette)
            : this(tester, initialNotice, palette, LanDiscovery.Discover)
        {
        }

        internal ConnectionWizardForm(ConnectionTester tester, string initialNotice, UiCompactPalette palette,
            Func<int, List<DiscoveryCandidate>> discover)
        {
            _tester = tester ?? new ConnectionTester();
            _palette = palette ?? UiCompactPalette.Current();
            _discover = discover ?? delegate { return new List<DiscoveryCandidate>(); };
            InitialNotice = initialNotice;
            BuildUi();
            Shown += delegate
            {
                BeginDiscovery();
                if (AddressBox.Text.Length == 0) DeviceList.Focus(); else TokenBox.Focus();
            };
        }

        private void BuildUi()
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
            ClientSize = new Size(580, 636);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);
            KeyPreview = true;

            int left = 32;
            int width = 516;

            Controls.Add(NewLabel("连接净化器", left, 20, width, 34, UiTheme.Font(22f, FontStyle.Bold), _palette.Text));
            Controls.Add(NewLabel("连接同一局域网内的净化器。可手动填写，或扫码从米家账号导入。",
                left, 56, width, 36, UiTheme.Font(12f, FontStyle.Regular), _palette.Muted));

            Panel divider = new Panel();
            divider.Left = left; divider.Top = 100; divider.Width = width; divider.Height = 1;
            divider.BackColor = _palette.Line;
            Controls.Add(divider);

            Controls.Add(NewLabel("局域网设备", left, 110, 120, 22, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            RescanButton = NewSecondaryButton("重新扫描", left + width - 116, 106, 116, 28);
            RescanButton.TabIndex = 1;
            RescanButton.AccessibleName = "重新扫描局域网设备";
            RescanButton.Click += delegate { BeginDiscovery(); };
            Controls.Add(RescanButton);

            ImportButton = NewSecondaryButton("从米家账号导入（扫码）", left + width - 116 - 8 - 176, 106, 176, 28);
            ImportButton.TabIndex = 2;
            ImportButton.AccessibleName = "从米家账号导入设备连接（扫码）";
            ImportButton.AccessibleDescription = "用米家 App 扫码读取净化器地址和令牌并回填；账号会话不会保存";
            ImportButton.Click += delegate { ShowImportDialog(); };
            Controls.Add(ImportButton);

            DeviceList = new ListBox();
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
            DeviceList.AccessibleName = "发现的局域网设备";
            DeviceList.AccessibleDescription = "选择一台设备后自动填写地址，也可以手动修改下方地址";
            DeviceList.SelectedIndexChanged += delegate
            {
                DiscoveryCandidate candidate = DeviceList.SelectedItem as DiscoveryCandidate;
                if (candidate != null) AddressBox.Text = candidate.Address;
            };
            Controls.Add(DeviceList);

            DiscoveryStatusLabel = NewLabel("", left, 206, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted);
            DiscoveryStatusLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(DiscoveryStatusLabel);

            Controls.Add(NewLabel("设备地址", left, 232, width, 20, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            AddressBox = NewTextBox(left, 254, width);
            AddressBox.AccessibleName = "设备地址";
            AddressBox.AccessibleDescription = "净化器在同一局域网中的 IPv4 地址，可手动填写";
            AddressBox.TextChanged += delegate { OnFieldEdited(AddressErrorLabel); };
            AddressBox.Leave += delegate { ValidateAddressField(); };
            Controls.Add(AddressBox);

            Controls.Add(NewLabel("从上方选择设备，或在此手动填写 IPv4 地址。发现不到时仍可继续连接。",
                left, 288, width, 20, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));
            AddressErrorLabel = NewLabel("", left, 308, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Error);
            AddressErrorLabel.Visible = false;
            Controls.Add(AddressErrorLabel);

            Controls.Add(NewLabel("设备令牌", left, 336, width - 172, 20, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text));
            TokenHelpButton = NewLinkButton("如何获取地址和令牌？", left + width - 164, 331, 164, 26);
            TokenHelpButton.TabIndex = 4;
            TokenHelpButton.AccessibleName = "查看获取设备地址和令牌的步骤";
            TokenHelpButton.Click += delegate { ShowConnectionGuide(); };
            Controls.Add(TokenHelpButton);
            TokenBox = NewTextBox(left, 358, width);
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
            Controls.Add(TokenBox);

            Controls.Add(NewLabel("32 个十六进制字符，只需录入一次，不是小米账号密码。\r\n令牌仅保存在本机，并由 Windows 当前用户加密保护。",
                left, 392, width, 38, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));
            TokenErrorLabel = NewLabel("", left, 430, width, 18, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Error);
            TokenErrorLabel.Visible = false;
            Controls.Add(TokenErrorLabel);

            Controls.Add(NewLabel("测试成功前不保存；扫码导入不保存账号会话，仍需完成本地测试。",
                left, 454, width, 20, UiTheme.Font(10.5f, FontStyle.Regular), _palette.Muted));

            RememberCheckBox = new CheckBox();
            RememberCheckBox.Left = left; RememberCheckBox.Top = 478; RememberCheckBox.Width = width; RememberCheckBox.Height = 24;
            RememberCheckBox.Text = "在本机记住此连接（Windows 当前用户加密）";
            RememberCheckBox.Checked = true;
            RememberCheckBox.Font = UiTheme.Font(10.5f, FontStyle.Regular);
            RememberCheckBox.ForeColor = _palette.Text;
            RememberCheckBox.BackColor = Color.Transparent;
            RememberCheckBox.UseVisualStyleBackColor = false;
            RememberCheckBox.UseMnemonic = false;
            RememberCheckBox.AccessibleName = "在本机记住此连接";
            RememberCheckBox.AccessibleDescription = "勾选时使用 Windows DPAPI 保存连接；取消后仅本次运行有效";
            Controls.Add(RememberCheckBox);

            StatusLabel = NewLabel("", left, 506, width, 40, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted);
            StatusLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(StatusLabel);

            LaterButton = NewSecondaryButton("稍后设置", 248, 564, 108, 40);
            LaterButton.TabIndex = 8;
            LaterButton.DialogResult = DialogResult.Cancel;
            LaterButton.AccessibleName = "稍后设置";
            Controls.Add(LaterButton);

            ConnectButton = NewPrimaryButton("测试并连接", 368, 564, 180, 40);
            ConnectButton.TabIndex = 7;
            ConnectButton.AccessibleName = "测试并连接";
            ConnectButton.Click += delegate { BeginConnectionTest(); };
            Controls.Add(ConnectButton);

            AcceptButton = ConnectButton;
            CancelButton = LaterButton;
            DeviceList.TabIndex = 0;
            AddressBox.TabIndex = 3;
            TokenBox.TabIndex = 5;
            RememberCheckBox.TabIndex = 6;

            if (!string.IsNullOrEmpty(InitialNotice))
                SetStatus(InitialNotice, _palette.Error);
            UpdateDiscoveryControls();
        }
        internal void BeginDiscovery()
        {
            if (_discovering || _busy) return;
            _discovering = true;
            UpdateDiscoveryControls();
            SetDiscoveryStatus("正在查找局域网设备…", _palette.Muted);
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<DiscoveryCandidate> found;
                try { found = _discover(1500); }
                catch { found = new List<DiscoveryCandidate>(); }
                if (found == null) found = new List<DiscoveryCandidate>();
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((Action)delegate { FinishDiscovery(found); });
                }
                catch { }
            });
        }

        private void FinishDiscovery(List<DiscoveryCandidate> found)
        {
            if (IsDisposed) return;
            _discovering = false;
            UpdateDiscoveryControls();
            ApplyDiscoveryResults(found);
        }

        internal void ApplyDiscoveryResults(List<DiscoveryCandidate> candidates)
        {
            DeviceList.BeginUpdate();
            try
            {
                DeviceList.Items.Clear();
                if (candidates != null)
                {
                    for (int i = 0; i < candidates.Count; i++)
                        if (candidates[i] != null) DeviceList.Items.Add(candidates[i]);
                }
            }
            finally { DeviceList.EndUpdate(); }

            if (DeviceList.Items.Count > 0)
            {
                bool wasEmpty = (AddressBox.Text ?? "").Trim().Length == 0;
                DeviceList.SelectedIndex = 0;
                if (wasEmpty && DeviceList.SelectedItem != null)
                    AddressBox.Text = ((DiscoveryCandidate)DeviceList.SelectedItem).Address;
                SetDiscoveryStatus("发现 " + DeviceList.Items.Count + " 台局域网设备。选择一项，或手动修改地址。", _palette.Text);
            }
            else
            {
                SetDiscoveryStatus("未自动发现设备。可点“重新扫描”，或在下方手动填写地址。", _palette.Muted);
                if (Visible && (AddressBox.Text ?? "").Trim().Length == 0) AddressBox.Focus();
            }
        }

        internal XiaomiImportForm CreateImportForm()
        {
            return new XiaomiImportForm(_palette, new XiaomiImportService());
        }

        private void ShowImportDialog()
        {
            if (_busy || _discovering) return;
            using (XiaomiImportForm form = CreateImportForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK && form.SelectedDevice != null)
                    ApplyImportedDevice(form.SelectedDevice);
            }
        }

        internal bool ApplyImportedDevice(XiaomiImportDevice device)
        {
            if (device == null || !device.HasValidConnectionInfo) return false;
            AddressBox.Text = device.Address;
            TokenBox.Text = device.Token;
            SetError(AddressErrorLabel, "");
            SetError(TokenErrorLabel, "");
            SetStatus("已从米家账号导入，请点击“测试并连接”完成验证。", _palette.StatusDot);
            if (ConnectButton.CanFocus) ConnectButton.Focus();
            return true;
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
                    guide.ShowDialog();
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
                SetStatus("请先修正上面标出的内容。", _palette.Error);
            }
            return ok;
        }

        internal void BeginConnectionTest()
        {
            if (_busy) return;
            string address;
            string token;
            if (!PrepareTest(out address, out token)) return;
            SetBusy(true);
            SetStatus("正在连接设备并读取状态…", _palette.Muted);
            ThreadPool.QueueUserWorkItem(delegate
            {
                ConnectionTestResult result;
                try { result = _tester.Test(address, token, 1200); }
                catch { result = ConnectionTestResult.Fail(ConnectionTestFailureKind.Device, "连接测试失败，请稍后重试。"); }
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((Action)delegate { FinishTest(result); });
                }
                catch { }
            });
        }

        private void FinishTest(ConnectionTestResult result)
        {
            if (IsDisposed) return;
            SetBusy(false);
            if (result != null && result.Success && result.Connection != null)
            {
                Connection = result.Connection;
                SetStatus(RememberConnection ? "连接测试成功，正在保存。" : "连接测试成功，仅本次运行有效。", _palette.StatusDot);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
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
                SetStatus(result.Message, _palette.Error);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            AddressBox.Enabled = !busy;
            TokenBox.Enabled = !busy;
            TokenHelpButton.Enabled = !busy;
            ImportButton.Enabled = !busy && !_discovering;
            RememberCheckBox.Enabled = !busy;
            ConnectButton.Enabled = !busy;
            LaterButton.Enabled = !busy;
            ConnectButton.Text = busy ? "正在测试连接…" : "测试并连接";
            UseWaitCursor = busy;
            UpdateDiscoveryControls();
        }

        private void UpdateDiscoveryControls()
        {
            bool enabled = !_busy && !_discovering;
            DeviceList.Enabled = enabled;
            RescanButton.Enabled = enabled;
            ImportButton.Enabled = enabled;
            RescanButton.Text = _discovering ? "正在扫描…" : "重新扫描";
        }

        private void OnFieldEdited(Label errorLabel)
        {
            SetError(errorLabel, "");
            if (_busy) return;
            if (AddressErrorLabel.Text.Length == 0 && TokenErrorLabel.Text.Length == 0 &&
                StatusLabel.ForeColor.ToArgb() == _palette.Error.ToArgb())
                SetStatus("", _palette.Muted);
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

        private void SetStatus(string text, Color color)
        {
            StatusLabel.Text = text ?? "";
            StatusLabel.ForeColor = color;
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
    }
}
