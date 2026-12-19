using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed partial class MainForm : Form
    {
        private const string FilterAll = "all";
        private const string FilterOn = "on";
        private const string FilterOff = "off";

        private readonly float scale;
        private readonly List<StartupEntry> entries = new List<StartupEntry>();
        private readonly List<StartupItem> items = new List<StartupItem>();
        private readonly ToolTip toolTip = new ToolTip();
        private readonly Font titleFont;
        private readonly Font subtitleFont;
        private readonly Font footerFont;

        private const string RestorePointDescription = "Автозапуск: перед изменением автозагрузки";

        private Label titleLabel;
        private Label subtitleLabel;
        private Label footerHint;
        private PillButton refreshButton;
        private PillButton restoreButton;
        private SearchBox searchBox;
        private PillButton filterAllButton;
        private PillButton filterOnButton;
        private PillButton filterOffButton;
        private FlowLayoutPanel listPanel;
        private SectionHeader userSectionHeader;
        private SectionHeader systemSectionHeader;
        private EmptyState emptyState;
        private AdminBadge adminBadge;
        private string currentFilter = FilterOn;
        private bool adjustingWidths;
        private bool loaded;
        private bool restoreInProgress;
        private bool restorePointCreated;
        private bool restorePromptAnswered;
        private int restoreButtonWidth;

        private int ListTop { get { return S(140); } }
        private int FooterHeight { get { return S(46); } }
        private int ListPadLeft { get { return S(24); } }
        private int ListPadTop { get { return S(2); } }
        private int ListPadRight { get { return S(24); } }
        private int ListPadBottom { get { return S(16); } }

        public MainForm()
        {
            using (Graphics g = CreateGraphics())
            {
                scale = g.DpiX / 96f;
            }

            Text = "Автозапуск";
            BackColor = Theme.Background;
            Font = Theme.Regular(9f);
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(S(880), S(660));
            MinimumSize = new Size(S(700), S(480));
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            titleFont = Theme.Semibold(21f);
            subtitleFont = Theme.Regular(9.5f);
            footerFont = Theme.Regular(8.75f);

            BuildControls();
            LayoutChrome();

            Resize += delegate { LayoutChrome(); };
            Shown += delegate
            {
                if (loaded) return;
                loaded = true;
                BeginInvoke((MethodInvoker)delegate { ReloadEntries(false); });
            };
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        private void BuildControls()
        {
            titleLabel = new Label();
            titleLabel.Text = "Автозапуск";
            titleLabel.Font = titleFont;
            titleLabel.ForeColor = Theme.Text;
            titleLabel.BackColor = Theme.Background;
            titleLabel.AutoSize = true;
            Controls.Add(titleLabel);

            subtitleLabel = new Label();
            subtitleLabel.Text = "Программы, которые запускаются при входе в Windows";
            subtitleLabel.Font = subtitleFont;
            subtitleLabel.ForeColor = Theme.Muted;
            subtitleLabel.BackColor = Theme.Background;
            subtitleLabel.AutoSize = true;
            Controls.Add(subtitleLabel);

            refreshButton = new PillButton();
            refreshButton.Text = "Обновить";
            refreshButton.Outlined = true;
            refreshButton.AccentColor = Theme.Accent;
            refreshButton.AccessibleName = "Обновить список автозагрузки";
            refreshButton.Selected += delegate { ReloadEntries(true); };
            Controls.Add(refreshButton);

            restoreButton = new PillButton();
            restoreButton.Text = "Точка восстановления";
            restoreButton.Font = Theme.Semibold(9f);
            restoreButton.Outlined = true;
            restoreButton.AccentColor = Theme.Accent;
            restoreButton.AccessibleName = "Создать точку восстановления системы";
            restoreButton.Selected += OnRestoreButtonClicked;
            Controls.Add(restoreButton);
            Size restoreSize = TextRenderer.MeasureText(restoreButton.Text, restoreButton.Font,
                new Size(S(500), S(40)), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            restoreButtonWidth = Math.Max(S(122), restoreSize.Width + S(34));
            toolTip.SetToolTip(restoreButton, "Создать точку восстановления системы перед изменениями");

            searchBox = new SearchBox(scale, "Поиск по названию");
            searchBox.QueryChanged += delegate { ApplyFilter(0); };
            Controls.Add(searchBox);
            toolTip.SetToolTip(searchBox, "Поиск программы по названию");

            filterAllButton = CreateFilterButton(Theme.Accent, delegate { SetFilter(FilterAll); });
            filterAllButton.AccessibleName = "Показать все программы";
            filterOnButton = CreateFilterButton(Theme.Success, delegate { SetFilter(FilterOn); });
            filterOnButton.AccessibleName = "Показать включённые программы";
            filterOffButton = CreateFilterButton(Color.FromArgb(100, 116, 139), delegate { SetFilter(FilterOff); });
            filterOffButton.AccessibleName = "Показать отключённые программы";
            filterOnButton.IsSelected = true;

            listPanel = new FlowLayoutPanel();
            listPanel.Dock = DockStyle.Fill;
            listPanel.FlowDirection = FlowDirection.TopDown;
            listPanel.WrapContents = false;
            listPanel.AutoScroll = true;
            listPanel.BackColor = Theme.Background;
            listPanel.Padding = new Padding(ListPadLeft, ListPadTop, ListPadRight, ListPadBottom);
            listPanel.Margin = new Padding(0);
            listPanel.TabStop = false;
            listPanel.Resize += delegate { AdjustRowWidths(); };
            Controls.Add(listPanel);

            userSectionHeader = new SectionHeader(scale);
            userSectionHeader.TitleText = "Пользовательские приложения";
            userSectionHeader.Margin = new Padding(0, 0, 0, S(8));
            systemSectionHeader = new SectionHeader(scale);
            systemSectionHeader.TitleText = "Системные";
            systemSectionHeader.Margin = new Padding(0, S(14), 0, S(8));

            emptyState = new EmptyState(scale);
            emptyState.Visible = true;
            Controls.Add(emptyState);
            emptyState.BringToFront();

            footerHint = new Label();
            footerHint.Text = "Изменения применяются сразу и вступают в силу после следующего входа в Windows.";
            footerHint.Font = footerFont;
            footerHint.ForeColor = Theme.Muted;
            footerHint.BackColor = Theme.Background;
            footerHint.AutoSize = false;
            footerHint.AutoEllipsis = true;
            footerHint.TextAlign = ContentAlignment.MiddleLeft;
            footerHint.UseMnemonic = false;
            Controls.Add(footerHint);

            adminBadge = new AdminBadge(scale, StartupService.IsAdministrator());
            Controls.Add(adminBadge);
        }

        private PillButton CreateFilterButton(Color color, EventHandler onClick)
        {
            PillButton button = new PillButton();
            button.AccentColor = color;
            button.SetColors(Theme.Muted, color, Color.White);
            button.Font = Theme.Semibold(9.5f);
            button.Selected += onClick;
            Controls.Add(button);
            return button;
        }

        private void LayoutChrome()
        {
            if (listPanel == null) return;
            Padding = new Padding(0, ListTop, 0, FooterHeight);

            titleLabel.Location = new Point(S(28), S(17));
            subtitleLabel.Location = new Point(S(30), S(59));

            int buttonW = S(122), buttonH = S(36);
            refreshButton.Size = new Size(buttonW, buttonH);
            refreshButton.Location = new Point(Math.Max(S(28), ClientSize.Width - S(28) - buttonW), S(25));
            restoreButton.Size = new Size(restoreButtonWidth, buttonH);
            restoreButton.Location = new Point(Math.Max(S(215), refreshButton.Left - S(8) - restoreButtonWidth), S(25));

            if (searchBox != null)
            {
                int searchHeight = S(32);
                int searchTop = S(25) + (buttonH - searchHeight) / 2;
                int searchMinLeft = S(200);
                int searchRight = restoreButton.Left - S(8);
                int searchWidth = Math.Min(S(220), Math.Max(S(120), searchRight - searchMinLeft));
                int searchLeft = Math.Max(searchMinLeft, searchRight - searchWidth);
                searchBox.Bounds = new Rectangle(searchLeft, searchTop, searchWidth, searchHeight);
            }

            int filterY = S(94);
            int x = S(28);
            int gap = S(8);
            foreach (PillButton button in new PillButton[] { filterOnButton, filterOffButton, filterAllButton })
            {
                button.Location = new Point(x, filterY);
                x += button.Width + gap;
            }

            int footerTop = ClientSize.Height - FooterHeight;
            adminBadge.Location = new Point(ClientSize.Width - S(28) - adminBadge.Width,
                footerTop + (FooterHeight - adminBadge.Height) / 2);
            int hintWidth = Math.Max(S(100), adminBadge.Left - S(18) - S(30));
            footerHint.Bounds = new Rectangle(S(30), footerTop, hintWidth, FooterHeight);

            int listHeight = Math.Max(S(120), ClientSize.Height - ListTop - FooterHeight);
            emptyState.Bounds = new Rectangle(0, ListTop, ClientSize.Width, listHeight);
            if (emptyState.Visible) emptyState.BringToFront();
        }

        private void LayoutFilterButtons()
        {
            int filterY = S(94);
            int x = S(28);
            int gap = S(8);
            foreach (PillButton button in new PillButton[] { filterOnButton, filterOffButton, filterAllButton })
            {
                button.Location = new Point(x, filterY);
                x += button.Width + gap;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int footerTop = ClientSize.Height - FooterHeight;
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, 0, footerTop, ClientSize.Width, footerTop);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                toolTip.Dispose();
                if (titleFont != null) titleFont.Dispose();
                if (subtitleFont != null) subtitleFont.Dispose();
                if (footerFont != null) footerFont.Dispose();
                if (userSectionHeader != null) userSectionHeader.Dispose();
                if (systemSectionHeader != null) systemSectionHeader.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
