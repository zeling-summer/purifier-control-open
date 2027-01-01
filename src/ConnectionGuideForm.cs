using System;
using System.Drawing;
using System.Windows.Forms;
using MiPurifierNext.Ui;

namespace MiPurifierNext
{
    public sealed class ConnectionGuideForm : Form
    {
        internal const string TokenToolReleasesUrl = "https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest";
        private readonly UiCompactPalette _palette;
        private readonly Func<string, bool> _openUrl;

        internal FlowLayoutPanel StepsPanel { get; private set; }
        internal Button DownloadPageButton { get; private set; }
        internal Button CloseButton { get; private set; }

        public ConnectionGuideForm()
            : this(UiCompactPalette.Current(), null)
        {
        }

        internal ConnectionGuideForm(UiCompactPalette palette)
            : this(palette, null)
        {
        }

        internal ConnectionGuideForm(UiCompactPalette palette, Func<string, bool> openUrl)
        {
            _palette = palette ?? UiCompactPalette.Current();
            _openUrl = openUrl ?? UiNative.OpenExternalUrl;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = Program.ProductName + " · 连接帮助";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            ClientSize = new Size(620, 540);
            BackColor = _palette.Background;
            ForeColor = _palette.Text;
            Font = UiTheme.Font(12f, FontStyle.Regular);
            KeyPreview = true;

            int left = 32;
            int width = 556;
            Controls.Add(NewLabel("连接帮助", left, 18, width, 32, UiTheme.Font(21f, FontStyle.Bold), _palette.Text));
            Controls.Add(NewLabel("无法自动发现或没有令牌时，先扫码导入，或按下面步骤手动连接。", left, 52, width, 28,
                UiTheme.Font(11.5f, FontStyle.Regular), _palette.Muted));

            StepsPanel = new FlowLayoutPanel();
            StepsPanel.Left = left; StepsPanel.Top = 88; StepsPanel.Width = width; StepsPanel.Height = 368;
            StepsPanel.FlowDirection = FlowDirection.TopDown;
            StepsPanel.WrapContents = false;
            StepsPanel.AutoScroll = true;
            StepsPanel.BackColor = _palette.Background;
            StepsPanel.BorderStyle = BorderStyle.None;
            StepsPanel.Padding = new Padding(0, 0, 0, 0);
            StepsPanel.TabStop = true;
            StepsPanel.AccessibleName = "连接步骤说明";
            Controls.Add(StepsPanel);

            int contentWidth = 548;
            AddStep(1, "优先：从米家账号扫码导入",
                "在连接向导点“从米家账号导入（扫码）”，用中国大陆米家 App 扫码并选择净化器。程序会回填地址和令牌，仍需点击“测试并连接”；不保存账号会话，也不提供云端控制。",
                contentWidth);
            AddStep(2, "确认同一局域网并找到 IPv4",
                "电脑与净化器连接同一个 Wi-Fi/局域网，设备在线；Windows 防火墙允许 UDP 54321。向导已发现就直接点选；否则在米家 App 的设备页查看“设备网络/网络信息”，或登录路由器查看联机设备。",
                contentWidth);
            AddStep(3, "准备 32 位设备令牌",
                "手动连接时，令牌是 32 个十六进制字符，不是小米账号密码或验证码。已有令牌可直接粘贴，也可先试内置扫码导入。仍无法获取时，可自行选择第三方工具（如 Xiaomi Cloud Tokens Extractor）；第三方工具不是小米官方产品，可能失效，只从其官方 GitHub Releases 下载，详细步骤见 docs/getting-token.md。下方“打开官方下载页”只会用浏览器打开页面，不会自动下载或运行它。",
                contentWidth);
            AddStep(4, "测试并排查",
                "填写地址和令牌，选择是否在本机记住连接，再点“测试并连接”。测试只发送只读查询；扫码导入只负责回填，不会跳过这次本地测试。失败时核对地址、令牌与 UDP 54321，不要公开令牌或原始 IP，完整说明见 docs/connection-guide.md。",
                contentWidth);

            UiPillButton downloadButton = new UiPillButton();
            downloadButton.Kind = UiButtonKind.Secondary;
            downloadButton.TextSize = 10.8f;
            downloadButton.Text = "打开官方下载页";
            downloadButton.Left = left; downloadButton.Top = 470; downloadButton.Width = 140; downloadButton.Height = 34;
            downloadButton.BackColor = _palette.Background;
            downloadButton.AccessibleName = "在浏览器中打开第三方取令牌工具的官方下载页";
            downloadButton.AccessibleDescription = "只打开浏览器中的 GitHub Releases 页面，不自动下载或运行任何程序";
            downloadButton.Click += delegate { OpenDownloadPage(); };
            Controls.Add(downloadButton);
            DownloadPageButton = downloadButton;

            UiPillButton closeButton = new UiPillButton();
            closeButton.Kind = UiButtonKind.Primary;
            closeButton.TextSize = 10.8f;
            closeButton.Text = "知道了";
            closeButton.Left = left + width - 100; closeButton.Top = 470; closeButton.Width = 100; closeButton.Height = 34;
            closeButton.BackColor = _palette.Background;
            closeButton.DialogResult = DialogResult.OK;
            closeButton.AccessibleName = "关闭连接帮助";
            Controls.Add(closeButton);
            CloseButton = closeButton;

            AcceptButton = CloseButton;
            CancelButton = CloseButton;
            StepsPanel.TabIndex = 0;
            DownloadPageButton.TabIndex = 1;
            CloseButton.TabIndex = 2;
        }

        internal bool OpenDownloadPage()
        {
            bool opened;
            try { opened = _openUrl(TokenToolReleasesUrl); }
            catch { opened = false; }
            if (!opened)
            {
                bool wasVisible = Visible;
                if (wasVisible) Hide();
                try { UiMessageBox.Info("无法自动打开浏览器。请手动在浏览器中访问：\n" + TokenToolReleasesUrl, "打开下载页"); }
                finally { if (wasVisible) Show(); }
            }
            return opened;
        }

        private void AddStep(int number, string heading, string body, int width)
        {
            GuideStepCard card = new GuideStepCard(_palette, number, heading, body, width);
            card.Margin = new Padding(0, 0, 0, 8);
            StepsPanel.Controls.Add(card);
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
    }
    internal sealed class GuideStepCard : Control
    {
        private readonly UiCompactPalette _palette;
        private readonly int _number;
        private readonly string _title;
        private readonly string _body;
        private readonly int _titleHeight;

        internal GuideStepCard(UiCompactPalette palette, int number, string title, string body, int width)
        {
            _palette = palette;
            _number = number;
            _title = title ?? "";
            _body = body ?? "";
            Text = _title + "\r\n" + _body;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = palette.Background;
            Font titleFont = UiTheme.Font(10.6f, FontStyle.Bold);
            Font bodyFont = UiTheme.Font(9.0f, FontStyle.Regular);
            int textWidth = Math.Max(60, width - 46);
            Size t = TextRenderer.MeasureText(_title, titleFont, new Size(textWidth, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            Size b = TextRenderer.MeasureText(_body, bodyFont, new Size(textWidth, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            _titleHeight = t.Height;
            Width = width;
            Height = Math.Max(42, 8 + t.Height + 1 + b.Height + 8);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(_palette.Background);
            UiDraw.Configure(g);
            UiDraw.FillRound(g, _palette.BackgroundSub, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 7f);
            float d = 18f;
            float cx = 12f, cy = 10f;
            using (SolidBrush circle = new SolidBrush(_palette.Accent))
                g.FillEllipse(circle, cx, cy, d, d);
            TextRenderer.DrawText(g, _number.ToString(System.Globalization.CultureInfo.InvariantCulture), UiTheme.Font(8.6f, FontStyle.Bold),
                new Rectangle((int)cx, (int)cy, (int)d, (int)d), _palette.OnAccent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            int textWidth = Math.Max(60, Width - 46);
            TextRenderer.DrawText(g, _title, UiTheme.Font(10.6f, FontStyle.Bold),
                new Rectangle(42, 7, textWidth, _titleHeight + 2), _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _body, UiTheme.Font(9.0f, FontStyle.Regular),
                new Rectangle(42, 8 + _titleHeight + 1, textWidth, Math.Max(10, Height - _titleHeight - 12)), _palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }
}
