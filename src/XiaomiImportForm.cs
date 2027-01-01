using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    internal enum XiaomiImportUiState
    {
        Loading = 0,
        WaitingForScan = 1,
        FetchingDevices = 2,
        Ready = 3,
        Empty = 4,
        Expired = 5,
        Error = 6
    }

    public sealed class XiaomiImportForm : Form
    {
        private const int MaxQrImageDimension = 1024;
        private const long MaxQrImagePixels = 1500000L;
        private readonly UiCompactPalette _palette;
        private readonly IXiaomiImportService _service;
        private readonly bool _ownsService;
        private int _generation;
        private CancellationTokenSource _cts;
        private Image _qrImage;
        private bool _accepted;

        internal XiaomiImportUiState UiState { get; private set; }
        internal PictureBox QrPicture { get; private set; }
        internal Panel QrHalo { get; private set; }
        internal Label QrHintLabel { get; private set; }
        internal Label ListTitleLabel { get; private set; }
        internal ListBox DeviceList { get; private set; }
        internal Label ContentTitleLabel { get; private set; }
        internal Label ContentBodyLabel { get; private set; }
        internal Label StatusLabel { get; private set; }
        internal Button ImportActionButton { get; private set; }
        internal Button CloseButton { get; private set; }
        public XiaomiImportDevice SelectedDevice { get; private set; }

        public XiaomiImportForm()
            : this(UiCompactPalette.Current(), new XiaomiImportService(), true)
        {
        }

        internal XiaomiImportForm(UiCompactPalette palette, IXiaomiImportService service)
            : this(palette, service, false)
        {
        }

        private XiaomiImportForm(UiCompactPalette palette, IXiaomiImportService service, bool ownsService)
        {
            _palette = palette ?? UiCompactPalette.Current();
            _service = service ?? new XiaomiImportService();
            _ownsService = ownsService;
            BuildUi();
            FormClosing += delegate { CleanupOnClose(); };
        }

        private void BuildUi()
        {
            Text = Program.ProductName + " · 从米家账号导入";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(580, 608);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);
            KeyPreview = true;

            int left = 32;
            int width = 516;
            Controls.Add(NewLabel("从米家账号导入", left, 20, width, 34, UiTheme.Font(22f, FontStyle.Bold), _palette.Text));
            Controls.Add(NewLabel("用米家 App 扫码并选择净化器。只读取你自己的家庭设备；账号会话仅本次使用，不会保存。",
                left, 58, width, 44, UiTheme.Font(11.2f, FontStyle.Regular), _palette.Muted));

            Panel divider = new Panel();
            divider.Left = left; divider.Top = 108; divider.Width = width; divider.Height = 1;
            divider.BackColor = _palette.Line;
            Controls.Add(divider);

            QrHalo = new Panel();
            QrHalo.Left = 170; QrHalo.Top = 120; QrHalo.Width = 240; QrHalo.Height = 240;
            QrHalo.BackColor = _palette.Card;
            QrHalo.Visible = false;
            QrPicture = new PictureBox();
            QrPicture.Left = 8; QrPicture.Top = 8; QrPicture.Width = 224; QrPicture.Height = 224;
            QrPicture.BackColor = Color.White;
            QrPicture.BorderStyle = BorderStyle.FixedSingle;
            QrPicture.SizeMode = PictureBoxSizeMode.Zoom;
            QrPicture.AccessibleName = "米家登录二维码";
            QrPicture.AccessibleDescription = "请使用米家 App 扫描二维码并在手机上确认登录";
            QrHalo.Controls.Add(QrPicture);
            Controls.Add(QrHalo);

            ListTitleLabel = NewLabel("选择净化器", left, 118, width, 22, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text);
            ListTitleLabel.Visible = false;
            ListTitleLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ListTitleLabel);

            DeviceList = new ListBox();
            DeviceList.Left = left; DeviceList.Top = 144; DeviceList.Width = width; DeviceList.Height = 286;
            DeviceList.Font = UiTheme.Font(11f, FontStyle.Regular);
            DeviceList.ForeColor = _palette.Text;
            DeviceList.BackColor = _palette.Card;
            DeviceList.BorderStyle = BorderStyle.FixedSingle;
            DeviceList.IntegralHeight = false;
            DeviceList.HorizontalScrollbar = false;
            DeviceList.SelectionMode = SelectionMode.One;
            DeviceList.DrawMode = DrawMode.OwnerDrawFixed;
            DeviceList.ItemHeight = 56;
            DeviceList.Visible = false;
            DeviceList.AccessibleName = "米家账号中的净化器";
            DeviceList.AccessibleDescription = "列出账号中识别到的空气净化器；选择后可填入地址和令牌";
            DeviceList.DrawItem += DeviceListDrawItem;
            DeviceList.SelectedIndexChanged += delegate { OnDeviceSelectionChanged(); };
            DeviceList.DoubleClick += delegate { AcceptSelectedDevice(); };
            DeviceList.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    AcceptSelectedDevice();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(DeviceList);

            ContentTitleLabel = NewLabel("", 40, 172, 500, 34, UiTheme.Font(15.5f, FontStyle.Bold), _palette.Text);
            ContentTitleLabel.TextAlign = ContentAlignment.MiddleCenter;
            ContentTitleLabel.Visible = false;
            ContentTitleLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ContentTitleLabel);

            ContentBodyLabel = NewLabel("", 64, 214, 452, 96, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted);
            ContentBodyLabel.TextAlign = ContentAlignment.MiddleCenter;
            ContentBodyLabel.Visible = false;
            ContentBodyLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ContentBodyLabel);

            QrHintLabel = NewLabel("打开米家 App，点右上角“+” → “扫一扫”\r\n在手机上确认后，会自动读取净化器列表。",
                40, 374, 500, 54, UiTheme.Font(10.8f, FontStyle.Regular), _palette.Muted);
            QrHintLabel.TextAlign = ContentAlignment.MiddleCenter;
            QrHintLabel.Visible = false;
            QrHintLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(QrHintLabel);

            StatusLabel = NewLabel("", left, 444, width, 58, UiTheme.Font(10.8f, FontStyle.Regular), _palette.Muted);
            StatusLabel.AccessibleName = "导入状态";
            StatusLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(StatusLabel);

            Panel footerLine = new Panel();
            footerLine.Left = left; footerLine.Top = 518; footerLine.Width = width; footerLine.Height = 1;
            footerLine.BackColor = _palette.Line;
            Controls.Add(footerLine);

            CloseButton = NewSecondaryButton("关闭", 272, 536, 110, 40);
            CloseButton.TabIndex = 2;
            CloseButton.DialogResult = DialogResult.Cancel;
            CloseButton.AccessibleName = "关闭并返回手动连接";
            Controls.Add(CloseButton);

            ImportActionButton = NewPrimaryButton("刷新二维码", 392, 536, 156, 40);
            ImportActionButton.TabIndex = 1;
            ImportActionButton.AccessibleName = "刷新二维码";
            ImportActionButton.Click += delegate { OnActionClicked(); };
            Controls.Add(ImportActionButton);

            DeviceList.TabIndex = 0;
            AcceptButton = ImportActionButton;
            CancelButton = CloseButton;
            SetState(XiaomiImportUiState.Loading);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            BeginImport();
        }

        internal void BeginImport()
        {
            if (IsDisposed || Disposing) return;
            _generation++;
            int generation = _generation;
            CancelCurrentToken();
            _accepted = false;
            SelectedDevice = null;
            ClearQrImage();
            ClearDeviceList();
            _service.Reset();
            CancellationTokenSource cts = new CancellationTokenSource();
            _cts = cts;
            CancellationToken token = cts.Token;

            SetState(XiaomiImportUiState.Loading);
            ShowMessage("正在准备扫码登录", "正在连接小米账号服务并获取二维码…");
            SetAction("刷新二维码", false);
            SetStatus("", _palette.Muted);
            if (CloseButton.CanFocus) ActiveControl = CloseButton;

            ThreadPool.QueueUserWorkItem(delegate
            {
                XiaomiQrChallenge challenge = null;
                XiaomiCloudException failure = null;
                try { challenge = _service.Start(token); }
                catch (OperationCanceledException) { return; }
                catch (XiaomiCloudException ex) { failure = ex; }
                catch (Exception) { failure = new XiaomiCloudException(XiaomiCloudErrorKind.Network, "无法获取二维码，请检查网络后重试。"); }
                PostToUi(delegate
                {
                    if (IsDisposed || generation != _generation) return;
                    if (failure != null) { ShowFailure(failure); return; }
                    ShowChallenge(generation, challenge, token);
                });
            });
        }

        private void ShowChallenge(int generation, XiaomiQrChallenge challenge, CancellationToken token)
        {
            if (challenge == null || challenge.QrImageBytes == null || challenge.QrImageBytes.Length == 0)
            {
                ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "二维码加载失败，请重试。"));
                return;
            }
            try
            {
                _qrImage = LoadQrBitmap(challenge.QrImageBytes);
            }
            catch (Exception)
            {
                ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "二维码图片无法显示，请刷新重试。"));
                return;
            }
            QrPicture.Image = _qrImage;
            SetState(XiaomiImportUiState.WaitingForScan);
            SetAction("刷新二维码", true);
            SetStatus("正在等待扫码确认…", _palette.Muted);
            if (ImportActionButton.CanFocus) ActiveControl = ImportActionButton;
            StartPollWorker(generation, challenge, token);
        }

        private void StartPollWorker(int generation, XiaomiQrChallenge challenge, CancellationToken token)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                XiaomiQrPollResult result = null;
                XiaomiCloudException failure = null;
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        Stopwatch watch = Stopwatch.StartNew();
                        result = _service.PollOnce(challenge, token);
                        if (result == null)
                        {
                            failure = new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "扫码确认响应无法识别，请重试。");
                            break;
                        }
                        if (result.State != XiaomiQrPollState.Pending) break;
                        if (watch.ElapsedMilliseconds < 250) Thread.Sleep(250);
                    }
                    if (token.IsCancellationRequested) return;
                }
                catch (OperationCanceledException) { return; }
                catch (XiaomiCloudException ex) { failure = ex; }
                catch (Exception) { failure = new XiaomiCloudException(XiaomiCloudErrorKind.Network, "扫码确认失败，请检查网络后重试。"); }

                PostToUi(delegate
                {
                    if (IsDisposed || generation != _generation)
                    {
                        if (result != null && result.Session != null) result.Session.Dispose();
                        return;
                    }
                    if (failure != null) { ShowFailure(failure); return; }
                    if (result == null) { ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "扫码确认失败，请重试。")); return; }
                    if (result.State == XiaomiQrPollState.Expired) { ShowExpired(); return; }
                    if (result.State == XiaomiQrPollState.Success && result.Session != null)
                    {
                        BeginFetchDevices(generation, result.Session, token);
                        return;
                    }
                    ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "登录未完成，请刷新二维码后重试。"));
                });
            });
        }

        private void BeginFetchDevices(int generation, XiaomiCloudSession session, CancellationToken token)
        {
            ClearQrImage();
            if (resultIsStale(generation)) { session.Dispose(); return; }
            SetState(XiaomiImportUiState.FetchingDevices);
            ShowMessage("登录成功，正在读取设备…", "只读取你自己的家庭和净化器列表，账号会话不会保存。");
            SetAction("刷新二维码", false);
            SetStatus("", _palette.Muted);
            if (CloseButton.CanFocus) ActiveControl = CloseButton;

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<XiaomiImportDevice> devices = null;
                XiaomiCloudException failure = null;
                try { devices = _service.LoadPurifiers(session, token); }
                catch (OperationCanceledException) { session.Dispose(); return; }
                catch (XiaomiCloudException ex) { failure = ex; }
                catch (Exception) { failure = new XiaomiCloudException(XiaomiCloudErrorKind.CloudUnavailable, "读取净化器列表失败，请稍后重试。"); }
                finally { session.Dispose(); }
                PostToUi(delegate
                {
                    if (IsDisposed || generation != _generation) return;
                    FinishFetchDevices(devices, failure);
                });
            });
        }

        private bool resultIsStale(int generation)
        {
            return IsDisposed || generation != _generation;
        }

        private void FinishFetchDevices(List<XiaomiImportDevice> devices, XiaomiCloudException failure)
        {
            _service.Reset();
            if (failure != null) { ShowFailure(failure); return; }
            if (devices == null)
            {
                ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "设备列表响应无法识别，请重试。"));
                return;
            }
            if (devices.Count == 0)
            {
                ClearDeviceList();
                SetState(XiaomiImportUiState.Empty);
                ShowMessage("未找到净化器设备", "账号下没有识别到空气净化器。\r\n请确认设备已加入米家 App，或关闭后手动连接。");
                SetStatus("仅显示你自己家庭中的净化器类型号。", _palette.Muted);
                SetAction("重新扫码", true);
                if (ImportActionButton.CanFocus) ActiveControl = ImportActionButton;
                return;
            }
            PopulateDeviceList(devices);
            SetState(XiaomiImportUiState.Ready);
            SetAction("使用此设备", false);
            SetStatus("请选择一台净化器。", _palette.Muted);
            if (DeviceList.CanFocus) ActiveControl = DeviceList;
        }

        private void PopulateDeviceList(List<XiaomiImportDevice> devices)
        {
            DeviceList.BeginUpdate();
            try
            {
                DeviceList.Items.Clear();
                for (int i = 0; i < devices.Count; i++)
                    if (devices[i] != null) DeviceList.Items.Add(devices[i]);
                DeviceList.SelectedIndex = -1;
                DeviceList.TopIndex = 0;
            }
            finally { DeviceList.EndUpdate(); }
            ListTitleLabel.Text = "选择净化器（" + DeviceList.Items.Count + " 台）";
        }

        private void OnDeviceSelectionChanged()
        {
            if (UiState != XiaomiImportUiState.Ready)
            {
                if (UiState != XiaomiImportUiState.Ready && ImportActionButton != null) ImportActionButton.Enabled = false;
                return;
            }
            XiaomiImportDevice device = DeviceList.SelectedItem as XiaomiImportDevice;
            if (device == null)
            {
                ImportActionButton.Enabled = false;
                SetStatus("请选择一台净化器。", _palette.Muted);
                return;
            }
            if (!device.HasValidConnectionInfo)
            {
                ImportActionButton.Enabled = false;
                SetStatus("该设备没有返回可用的局域网地址或令牌，请确认设备在线，或关闭后手动连接。", _palette.Warning);
                return;
            }
            ImportActionButton.Enabled = true;
            if (device.IsOnline)
                SetStatus("已选择：" + device.Name + "。点击“使用此设备”后返回向导继续测试连接。", _palette.Muted);
            else
                SetStatus("已选择离线设备：" + device.Name + "。仍可导入，但本地连接测试可能失败。", _palette.Warning);
        }

        private void AcceptSelectedDevice()
        {
            if (UiState != XiaomiImportUiState.Ready || ImportActionButton == null || !ImportActionButton.Enabled) return;
            XiaomiImportDevice device = DeviceList.SelectedItem as XiaomiImportDevice;
            if (device == null || !device.HasValidConnectionInfo) return;
            _generation++;
            CancelCurrentToken();
            _service.Reset();
            ClearQrImage();
            ClearDeviceList();
            _accepted = true;
            SelectedDevice = device;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnActionClicked()
        {
            if (UiState == XiaomiImportUiState.Ready)
            {
                AcceptSelectedDevice();
                return;
            }
            if (ImportActionButton.Enabled) BeginImport();
        }

        private void ShowExpired()
        {
            ClearQrImage();
            ClearDeviceList();
            _service.Reset();
            SetState(XiaomiImportUiState.Expired);
            ShowMessage("二维码已过期", "请点击“刷新二维码”重新获取，然后继续用米家 App 扫码。");
            SetStatus("旧二维码和临时会话已丢弃，不会保存。", _palette.Muted);
            SetAction("刷新二维码", true);
            if (ImportActionButton.CanFocus) ActiveControl = ImportActionButton;
        }

        private void ShowFailure(XiaomiCloudException failure)
        {
            ClearQrImage();
            ClearDeviceList();
            _service.Reset();
            SetState(XiaomiImportUiState.Error);
            string title;
            string body;
            switch (failure == null ? XiaomiCloudErrorKind.Network : failure.Kind)
            {
                case XiaomiCloudErrorKind.VerificationRequired:
                    title = "需要完成手机验证"; body = "请先在手机上完成小米账号验证，再点击“重试”重新获取二维码。"; break;
                case XiaomiCloudErrorKind.LoginRejected:
                    title = "登录未被接受"; body = "小米账号暂未接受本次登录，请稍后重试或关闭后手动连接。"; break;
                case XiaomiCloudErrorKind.Timeout:
                    title = "连接超时"; body = "获取二维码或确认登录超时，请检查网络后重试。"; break;
                case XiaomiCloudErrorKind.SessionExchange:
                    title = "登录会话交换失败"; body = "登录服务没有返回有效会话，请检查网络后重试。"; break;
                case XiaomiCloudErrorKind.PermissionDenied:
                    title = "无法访问小米账号服务"; body = "小米服务拒绝了本次请求，请检查账号权限后重试。"; break;
                case XiaomiCloudErrorKind.CloudUnavailable:
                    title = "读取设备列表失败"; body = "小米服务暂时不可用，请稍后重试；也可以关闭后手动填写地址和令牌。"; break;
                case XiaomiCloudErrorKind.Network:
                    title = "网络连接失败"; body = "无法连接小米服务，请检查网络后重试；也可以关闭后手动连接。"; break;
                case XiaomiCloudErrorKind.Protocol:
                    title = "扫码导入失败"; body = "小米服务返回了无法识别的结果，请重试或关闭后手动连接。"; break;
                default:
                    title = "扫码导入失败"; body = "请重试，或关闭后手动填写地址和令牌。"; break;
            }
            ShowMessage(title, body);
            SetStatus("关闭后仍可手动填写地址和令牌。", _palette.Muted);
            SetAction("重试", true);
            if (ImportActionButton.CanFocus) ActiveControl = ImportActionButton;
        }

        private void SetState(XiaomiImportUiState state)
        {
            UiState = state;
            SyncListMetrics();
            bool showQr = state == XiaomiImportUiState.WaitingForScan;
            QrHalo.Visible = showQr;
            QrPicture.Visible = showQr;
            QrHintLabel.Visible = showQr;
            bool showList = state == XiaomiImportUiState.Ready;
            ListTitleLabel.Visible = showList;
            DeviceList.Visible = showList;
            bool showMessage = state == XiaomiImportUiState.Loading || state == XiaomiImportUiState.FetchingDevices ||
                state == XiaomiImportUiState.Empty || state == XiaomiImportUiState.Expired || state == XiaomiImportUiState.Error;
            ContentTitleLabel.Visible = showMessage;
            ContentBodyLabel.Visible = showMessage;
            ContentTitleLabel.AccessibleRole = AccessibleRole.StaticText;
            ContentBodyLabel.AccessibleRole = state == XiaomiImportUiState.Error ? AccessibleRole.Alert : AccessibleRole.StaticText;
            StatusLabel.AccessibleRole = state == XiaomiImportUiState.Error ? AccessibleRole.Alert : AccessibleRole.StaticText;
            StatusLabel.TextAlign = state == XiaomiImportUiState.Ready ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter;
            UseWaitCursor = state == XiaomiImportUiState.Loading || state == XiaomiImportUiState.FetchingDevices;
            if (!showQr) { QrPicture.Image = null; ClearQrImage(); }
        }

        private void SyncListMetrics()
        {
            if (DeviceList == null) return;
            float s = Math.Max(1f, (float)ClientSize.Width / 580f);
            int height = Math.Max(56, (int)Math.Round(56f * s));
            if (DeviceList.ItemHeight != height) DeviceList.ItemHeight = height;
        }

        private void ShowMessage(string title, string body)
        {
            ContentTitleLabel.Text = title ?? "";
            ContentBodyLabel.Text = body ?? "";
        }

        private void SetAction(string text, bool enabled)
        {
            ImportActionButton.Text = text ?? "";
            ImportActionButton.Enabled = enabled;
            ImportActionButton.AccessibleName = text ?? "";
            UiPillButton pill = ImportActionButton as UiPillButton;
            if (pill != null)
            {
                UiButtonKind desired = UiState == XiaomiImportUiState.WaitingForScan ? UiButtonKind.Secondary : UiButtonKind.Primary;
                if (pill.Kind != desired) { pill.Kind = desired; pill.Invalidate(); }
            }
        }

        private void SetStatus(string text, Color color)
        {
            StatusLabel.Text = text ?? "";
            StatusLabel.ForeColor = color;
        }

        private static Bitmap LoadQrBitmap(byte[] bytes)
        {
            using (MemoryStream stream = new MemoryStream(bytes))
            using (Image image = Image.FromStream(stream, false, false))
            {
                if (image.Width <= 0 || image.Height <= 0 ||
                    image.Width > MaxQrImageDimension || image.Height > MaxQrImageDimension ||
                    (long)image.Width * image.Height > MaxQrImagePixels)
                    throw new InvalidDataException("二维码图片尺寸超出限制。");
                return new Bitmap(image);
            }
        }

        private void ClearQrImage()
        {
            if (QrPicture != null) QrPicture.Image = null;
            if (_qrImage != null)
            {
                try { _qrImage.Dispose(); } catch { }
                _qrImage = null;
            }
        }

        private void ClearDeviceList()
        {
            if (DeviceList == null) return;
            DeviceList.BeginUpdate();
            try { DeviceList.Items.Clear(); DeviceList.SelectedIndex = -1; }
            finally { DeviceList.EndUpdate(); }
        }

        private void CancelCurrentToken()
        {
            CancellationTokenSource cts = _cts;
            _cts = null;
            if (cts == null) return;
            try { cts.Cancel(); } catch { }
            try { cts.Dispose(); } catch { }
        }

        private void CleanupOnClose()
        {
            _generation++;
            CancelCurrentToken();
            try { _service.Reset(); } catch { }
            ClearQrImage();
            ClearDeviceList();
            if (!_accepted) SelectedDevice = null;
        }

        private void PostToUi(Action action)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated) BeginInvoke(action);
            }
            catch { }
        }

        private void DeviceListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            Graphics g = e.Graphics;
            Rectangle r = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush fill = new SolidBrush(selected ? _palette.AccentSoft : _palette.Card))
                g.FillRectangle(fill, r);
            XiaomiImportDevice device = DeviceList.Items[e.Index] as XiaomiImportDevice;
            if (device == null) return;
            string name = device.Name;
            string sub = device.Model + (device.HomeName.Length > 0 ? " · " + device.HomeName : "");
            string tag = !device.HasValidConnectionInfo ? "信息不全" : (device.IsOnline ? "在线" : "离线");
            Color tagColor = !device.HasValidConnectionInfo ? _palette.Warning : (device.IsOnline ? _palette.StatusDot : _palette.Muted);
            float s = Math.Max(1f, (float)ClientSize.Width / 580f);
            int leftPad = (int)Math.Round(14f * s);
            int textWidth = Math.Max(40, r.Width - (int)Math.Round(128f * s));
            TextRenderer.DrawText(g, name, UiTheme.Font(11.2f * s, selected ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle(r.Left + leftPad, r.Top + (int)Math.Round(7f * s), textWidth, (int)Math.Round(22f * s)),
                selected ? _palette.AccentText : _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, sub, UiTheme.Font(9.8f * s, FontStyle.Regular),
                new Rectangle(r.Left + leftPad, r.Top + (int)Math.Round(30f * s), textWidth, (int)Math.Round(19f * s)), _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, tag, UiTheme.Font(9.6f * s, FontStyle.Bold),
                new Rectangle(r.Right - (int)Math.Round(108f * s), r.Top, (int)Math.Round(94f * s), r.Height), tagColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            using (Pen line = new Pen(_palette.Line, 1f))
                g.DrawLine(line, r.Left + (int)Math.Round(8f * s), r.Bottom - 1, r.Right - (int)Math.Round(8f * s), r.Bottom - 1);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _generation++;
                CancelCurrentToken();
                try { _service.Reset(); } catch { }
                if (_ownsService) { try { _service.Dispose(); } catch { } }
                ClearQrImage();
                ClearDeviceList();
            }
            base.Dispose(disposing);
        }
    }
}