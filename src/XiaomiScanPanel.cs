using System;
using System.Collections.Generic;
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

    internal sealed class XiaomiScanPanel : UserControl
    {
        private const int MaxQrImageDimension = 1024;
        private const long MaxQrImagePixels = 1500000L;
        private readonly UiCompactPalette _palette;
        private readonly IXiaomiImportService _service;
        private readonly bool _ownsService;
        private int _generation;
        private CancellationTokenSource _cts;
        private Image _qrImage;
        private bool _disposed;
        private string _actionText = "请稍候";
        private bool _actionEnabled;
        private bool _actionPrimary;
        private string _statusText = "";
        private Color _statusColor;
        private bool _statusAlert;

        internal XiaomiImportUiState UiState { get; private set; }
        internal PictureBox QrPicture { get; private set; }
        internal Panel QrHalo { get; private set; }
        internal Label QrHintLabel { get; private set; }
        internal Label ListTitleLabel { get; private set; }
        internal ListBox DeviceList { get; private set; }
        internal Label ContentTitleLabel { get; private set; }
        internal Label ContentBodyLabel { get; private set; }
        internal string PrimaryActionText { get { return _actionText; } }
        internal bool PrimaryActionEnabled { get { return _actionEnabled; } }
        internal bool PrimaryActionIsPrimary { get { return _actionPrimary; } }
        internal string StatusText { get { return _statusText; } }
        internal Color StatusColor { get { return _statusColor; } }
        internal bool StatusAlert { get { return _statusAlert; } }
        internal XiaomiImportDevice SelectedDevice
        {
            get { return DeviceList == null ? null : DeviceList.SelectedItem as XiaomiImportDevice; }
        }

        internal event Action StateChanged;
        internal event Action<string, Color, bool> StatusChanged;
        internal event Action<XiaomiImportDevice> VerifyRequested;

        internal XiaomiScanPanel(UiCompactPalette palette)
            : this(palette, new XiaomiImportService(), true)
        {
        }

        internal XiaomiScanPanel(UiCompactPalette palette, IXiaomiImportService service)
            : this(palette, service, false)
        {
        }

        private XiaomiScanPanel(UiCompactPalette palette, IXiaomiImportService service, bool ownsService)
        {
            _palette = palette ?? UiCompactPalette.Current();
            _service = service ?? new XiaomiImportService();
            _ownsService = ownsService;
            _statusColor = _palette.Muted;
            SetStyle(ControlStyles.Selectable, true);
            BuildUi();
            SetState(XiaomiImportUiState.Loading);
        }

        private void BuildUi()
        {
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);
            TabStop = true;
            AccessibleName = "米家账号扫码连接";

            QrHalo = new Panel();
            QrHalo.Left = 138; QrHalo.Top = 4; QrHalo.Width = 240; QrHalo.Height = 240;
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

            ListTitleLabel = NewLabel("选择净化器", 0, 0, 516, 22, UiTheme.Font(11.5f, FontStyle.Bold), _palette.Text);
            ListTitleLabel.Visible = false;
            ListTitleLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ListTitleLabel);

            DeviceList = new ListBox();
            DeviceList.Left = 0; DeviceList.Top = 26; DeviceList.Width = 516; DeviceList.Height = 334;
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
            DeviceList.TabIndex = 0;
            DeviceList.AccessibleName = "米家账号中的净化器";
            DeviceList.AccessibleDescription = "列出账号中识别到的空气净化器；选择后可验证并连接";
            DeviceList.DrawItem += DeviceListDrawItem;
            DeviceList.SelectedIndexChanged += delegate { OnDeviceSelectionChanged(); };
            DeviceList.DoubleClick += delegate { PerformPrimaryAction(); };
            DeviceList.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    PerformPrimaryAction();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(DeviceList);

            ContentTitleLabel = NewLabel("", 8, 118, 500, 34, UiTheme.Font(15.5f, FontStyle.Bold), _palette.Text);
            ContentTitleLabel.TextAlign = ContentAlignment.MiddleCenter;
            ContentTitleLabel.Visible = false;
            ContentTitleLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ContentTitleLabel);

            ContentBodyLabel = NewLabel("", 32, 160, 452, 96, UiTheme.Font(11f, FontStyle.Regular), _palette.Muted);
            ContentBodyLabel.TextAlign = ContentAlignment.MiddleCenter;
            ContentBodyLabel.Visible = false;
            ContentBodyLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(ContentBodyLabel);

            QrHintLabel = NewLabel("打开米家 App，点右上角“+” → “扫一扫”\r\n在手机上确认后，会自动读取净化器列表。",
                8, 250, 500, 54, UiTheme.Font(10.8f, FontStyle.Regular), _palette.Muted);
            QrHintLabel.TextAlign = ContentAlignment.MiddleCenter;
            QrHintLabel.Visible = false;
            QrHintLabel.AccessibleRole = AccessibleRole.StaticText;
            Controls.Add(QrHintLabel);
        }

        internal void BeginImport()
        {
            if (_disposed || Disposing) return;
            _generation++;
            int generation = _generation;
            CancelCurrentToken();
            ClearQrImage();
            ClearDeviceList();
            _service.Reset();
            CancellationTokenSource cts = new CancellationTokenSource();
            _cts = cts;
            CancellationToken token = cts.Token;

            SetState(XiaomiImportUiState.Loading);
            ShowMessage("正在准备扫码登录", "正在连接小米账号服务并获取二维码…");
            SetAction("请稍候", false, false);
            SetStatus("", _palette.Muted, false);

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
                    if (_disposed || generation != _generation) return;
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
            try { _qrImage = LoadQrBitmap(challenge.QrImageBytes); }
            catch (Exception)
            {
                ShowFailure(new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "二维码图片无法显示，请刷新重试。"));
                return;
            }
            QrPicture.Image = _qrImage;
            SetState(XiaomiImportUiState.WaitingForScan);
            SetAction("刷新二维码", true, false);
            SetStatus("正在等待扫码确认…", _palette.Muted, false);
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
                        DateTime started = DateTime.UtcNow;
                        result = _service.PollOnce(challenge, token);
                        if (result == null)
                        {
                            failure = new XiaomiCloudException(XiaomiCloudErrorKind.Protocol, "扫码确认响应无法识别，请重试。");
                            break;
                        }
                        if (result.State != XiaomiQrPollState.Pending) break;
                        if ((DateTime.UtcNow - started).TotalMilliseconds < 250) Thread.Sleep(250);
                    }
                    if (token.IsCancellationRequested) return;
                }
                catch (OperationCanceledException) { return; }
                catch (XiaomiCloudException ex) { failure = ex; }
                catch (Exception) { failure = new XiaomiCloudException(XiaomiCloudErrorKind.Network, "扫码确认失败，请检查网络后重试。"); }

                PostToUi(delegate
                {
                    if (_disposed || generation != _generation)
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
            if (_disposed || generation != _generation) { session.Dispose(); return; }
            SetState(XiaomiImportUiState.FetchingDevices);
            ShowMessage("登录成功，正在读取设备…", "只读取你自己的家庭和净化器列表，账号会话不会保存。");
            SetAction("请稍候", false, false);
            SetStatus("", _palette.Muted, false);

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
                    if (_disposed || generation != _generation) return;
                    FinishFetchDevices(devices, failure);
                });
            });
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
                ShowMessage("未找到净化器设备", "账号下没有识别到空气净化器。\r\n请确认设备已加入米家 App，或切换手动连接。");
                SetStatus("仅显示你自己家庭中的净化器类型号。", _palette.Muted, false);
                SetAction("重新扫码", true, true);
                return;
            }
            PopulateDeviceList(devices);
            SetState(XiaomiImportUiState.Ready);
            SetAction("验证并连接", false, true);
            SetStatus("请选择一台净化器。", _palette.Muted, false);
            if (DeviceList.CanFocus) DeviceList.Focus();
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
            if (UiState != XiaomiImportUiState.Ready) return;
            XiaomiImportDevice device = SelectedDevice;
            if (device == null)
            {
                SetAction("验证并连接", false, true);
                SetStatus("请选择一台净化器。", _palette.Muted, false);
                return;
            }
            if (!device.HasValidConnectionInfo)
            {
                SetAction("验证并连接", false, true);
                SetStatus("该设备没有返回可用的局域网地址或令牌，请确认设备在线，或切换手动连接。", _palette.Warning, false);
                return;
            }
            SetAction("验证并连接", true, true);
            if (device.IsOnline)
                SetStatus("已选择：" + device.Name + "。点击“验证并连接”执行本地只读测试。", _palette.Muted, false);
            else
                SetStatus("已选择离线设备：" + device.Name + "。仍可验证，但本地连接测试可能失败。", _palette.Warning, false);
        }

        internal void PerformPrimaryAction()
        {
            if (_disposed) return;
            if (UiState == XiaomiImportUiState.Ready)
            {
                if (!_actionEnabled) return;
                XiaomiImportDevice device = SelectedDevice;
                if (device == null || !device.HasValidConnectionInfo) return;
                Action<XiaomiImportDevice> handler = VerifyRequested;
                if (handler != null) handler(device);
                return;
            }
            if (_actionEnabled) BeginImport();
        }

        internal void ShowVerificationFailure(string message)
        {
            if (_disposed || UiState != XiaomiImportUiState.Ready) return;
            XiaomiImportDevice device = SelectedDevice;
            SetAction("重试验证", device != null && device.HasValidConnectionInfo, true);
            SetStatus(string.IsNullOrWhiteSpace(message) ? "本地连接测试失败，请重试或切换手动连接。" : message, _palette.Error, true);
        }

        internal void Cancel()
        {
            if (_disposed) return;
            _generation++;
            CancelCurrentToken();
            _service.Reset();
            ClearQrImage();
            ClearDeviceList();
            SetState(XiaomiImportUiState.Loading);
            ShowMessage("正在准备扫码登录", "正在连接小米账号服务并获取二维码…");
            SetAction("请稍候", false, false);
            SetStatus("", _palette.Muted, false);
        }

        private void ShowExpired()
        {
            ClearQrImage();
            ClearDeviceList();
            _service.Reset();
            SetState(XiaomiImportUiState.Expired);
            ShowMessage("二维码已过期", "请点击“刷新二维码”重新获取，然后继续用米家 App 扫码。");
            SetStatus("旧二维码和临时会话已丢弃，不会保存。", _palette.Muted, false);
            SetAction("刷新二维码", true, true);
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
                    title = "登录未被接受"; body = "小米账号暂未接受本次登录，请稍后重试或切换手动连接。"; break;
                case XiaomiCloudErrorKind.Timeout:
                    title = "连接超时"; body = "获取二维码或确认登录超时，请检查网络后重试。"; break;
                case XiaomiCloudErrorKind.SessionExchange:
                    title = "登录会话交换失败"; body = "登录服务没有返回有效会话，请检查网络后重试。"; break;
                case XiaomiCloudErrorKind.PermissionDenied:
                    title = "无法访问小米账号服务"; body = "小米服务拒绝了本次请求，请检查账号权限后重试。"; break;
                case XiaomiCloudErrorKind.CloudUnavailable:
                    title = "读取设备列表失败"; body = "小米服务暂时不可用，请稍后重试；也可以切换手动连接填写地址和令牌。"; break;
                case XiaomiCloudErrorKind.Network:
                    title = "网络连接失败"; body = "无法连接小米服务，请检查网络后重试；也可以切换手动连接。"; break;
                case XiaomiCloudErrorKind.Protocol:
                    title = "扫码导入失败"; body = "小米服务返回了无法识别的结果，请重试或切换手动连接。"; break;
                default:
                    title = "扫码导入失败"; body = "请重试，或切换手动连接填写地址和令牌。"; break;
            }
            ShowMessage(title, body);
            SetStatus("可重试，或点击“使用设备令牌手动连接”。", _palette.Muted, true);
            SetAction("重试", true, true);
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
            if (!showQr) { QrPicture.Image = null; ClearQrImage(); }
            RaiseStateChanged();
        }

        private void SyncListMetrics()
        {
            if (DeviceList == null) return;
            float s = Math.Max(1f, (float)Width / 516f);
            int height = Math.Max(56, (int)Math.Round(56f * s));
            if (DeviceList.ItemHeight != height) DeviceList.ItemHeight = height;
        }

        private void ShowMessage(string title, string body)
        {
            ContentTitleLabel.Text = title ?? "";
            ContentBodyLabel.Text = body ?? "";
        }

        private void SetAction(string text, bool enabled, bool primary)
        {
            _actionText = text ?? "";
            _actionEnabled = enabled;
            _actionPrimary = primary;
            RaiseStateChanged();
        }

        private void SetStatus(string text, Color color, bool alert)
        {
            _statusText = text ?? "";
            _statusColor = color;
            _statusAlert = alert;
            Action<string, Color, bool> handler = StatusChanged;
            if (handler != null) handler(_statusText, _statusColor, _statusAlert);
        }

        private void RaiseStateChanged()
        {
            Action handler = StateChanged;
            if (handler != null) handler();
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

        private void PostToUi(Action action)
        {
            try
            {
                if (!_disposed && IsHandleCreated) BeginInvoke(action);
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
            float s = Math.Max(1f, (float)Width / 516f);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _disposed = true;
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