using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class StartupItem : Control
    {
        private readonly StartupEntry entry;
        private readonly float scale;
        private readonly ToggleSwitch toggle;
        private readonly ToolTip toolTip;
        private readonly Font nameFont;
        private readonly Font commandFont;
        private readonly Font badgeFont;
        private readonly Font statusFont;
        private readonly Font letterFont;
        private Bitmap iconBitmap;
        private bool hover;
        private const TextFormatFlags LeftFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        private const TextFormatFlags RightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        private const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        public event EventHandler ToggleRequested;

        public StartupEntry Entry { get { return entry; } }
        public ToggleSwitch Toggle { get { return toggle; } }

        public StartupItem(StartupEntry entry, float scale, ToolTip toolTip)
        {
            this.entry = entry;
            this.scale = scale;
            this.toolTip = toolTip;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            Size = new Size(S(640), S(86));
            Margin = new Padding(0, 0, 0, S(10));
            TabStop = false;

            nameFont = Theme.Semibold(10.5f);
            commandFont = Theme.Regular(9f);
            badgeFont = Theme.Semibold(8f);
            statusFont = Theme.Regular(9f);
            letterFont = Theme.Semibold(14f);
            iconBitmap = LoadIcon(entry.ExecutablePath);

            toggle = new ToggleSwitch();
            toggle.Size = new Size(S(48), S(26));
            toggle.BackColor = Theme.Card;
            toggle.AccessibleName = "Автозагрузка: " + entry.Name;
            toggle.CheckedChanged += OnToggleChanged;
            toggle.MouseEnter += delegate { };
            Controls.Add(toggle);

            UpdateState(entry.Enabled, false);

            if (toolTip != null)
            {
                string tip = entry.Name + "\r\n" + entry.Command + "\r\n" + entry.LocationDetail;
                toolTip.SetToolTip(this, tip);
                toolTip.SetToolTip(toggle, (entry.Enabled ? "Включено" : "Отключено") + ": " + entry.Name);
            }
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        public void UpdateState(bool enabled, bool animate)
        {
            toggle.SetChecked(enabled, animate);
            toggle.AccessibleDescription = enabled ? "Включено" : "Отключено";
            Invalidate();
        }

        private void OnToggleChanged(object sender, EventArgs e)
        {
            EventHandler handler = ToggleRequested;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (toggle != null)
            {
                toggle.Location = new Point(Width - S(16) - toggle.Width, (Height - toggle.Height) / 2);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                hover = false;
                Invalidate();
            }
            Cursor = Cursors.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = GetNameRect().Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !GetNameRect().Contains(e.Location)) return;
            try
            {
                Clipboard.SetText(entry.Name ?? string.Empty);
                if (toolTip != null)
                {
                    Rectangle nameRect = GetNameRect();
                    toolTip.Show("Название скопировано", this, nameRect.Left, nameRect.Bottom + S(2), 1500);
                }
            }
            catch { }
        }

        private Rectangle GetNameRect()
        {
            int switchLeft = Width - S(16) - toggle.Width;
            int statusWidth = S(86);
            int statusLeft = switchLeft - S(8) - statusWidth;
            int textX = S(68);
            int textRight = statusLeft - S(10);
            int textWidth = Math.Max(S(40), textRight - textX);
            return new Rectangle(textX, S(10), textWidth, S(23));
        }

        private static Bitmap LoadIcon(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                if (!File.Exists(path)) return null;
                using (Icon icon = Icon.ExtractAssociatedIcon(path))
                {
                    if (icon == null) return null;
                    return icon.ToBitmap();
                }
            }
            catch { return null; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath cardPath = Theme.RoundedRect(card, S(12)))
            using (SolidBrush fill = new SolidBrush(Theme.Card))
            {
                g.FillPath(fill, cardPath);
                Color borderColor = hover ? Theme.Blend(Theme.Border, Theme.Accent, 0.38f) : Theme.Border;
                using (Pen border = new Pen(borderColor, 1f))
                {
                    g.DrawPath(border, cardPath);
                }
            }

            int tileSize = S(40);
            int tileX = S(14);
            int tileY = (Height - tileSize) / 2;
            RectangleF tile = new RectangleF(tileX, tileY, tileSize, tileSize);
            Color tileBack, tileFore;
            GetTileColors(out tileBack, out tileFore);
            using (GraphicsPath tilePath = Theme.RoundedRect(tile, S(10)))
            using (SolidBrush tileBrush = new SolidBrush(tileBack))
            {
                g.FillPath(tileBrush, tilePath);
            }
            if (iconBitmap != null)
            {
                int iconSize = S(26);
                g.DrawImage(iconBitmap, new Rectangle(tileX + (tileSize - iconSize) / 2, tileY + (tileSize - iconSize) / 2, iconSize, iconSize));
            }
            else
            {
                string letter = Initial(entry.Name);
                TextRenderer.DrawText(g, letter, letterFont, new Rectangle(tileX, tileY, tileSize, tileSize), tileFore, CenterFlags);
            }

            int switchLeft = Width - S(16) - toggle.Width;
            int statusWidth = S(86);
            int statusLeft = switchLeft - S(8) - statusWidth;
            Rectangle statusRect = new Rectangle(statusLeft, (Height - S(22)) / 2, statusWidth, S(22));
            TextRenderer.DrawText(g, entry.Enabled ? "Включено" : "Отключено", statusFont, statusRect,
                entry.Enabled ? Theme.Accent : Theme.Muted, RightFlags);

            int textX = S(68);
            Rectangle nameRect = GetNameRect();
            TextRenderer.DrawText(g, entry.Name, nameFont, nameRect, Theme.Text, LeftFlags);

            Rectangle commandRect = new Rectangle(textX, S(33), nameRect.Width, S(20));
            TextRenderer.DrawText(g, entry.Command, commandFont, commandRect, Theme.Muted, LeftFlags);

            Color badgeBack, badgeFore;
            GetBadgeColors(entry.Kind, out badgeBack, out badgeFore);
            string badgeText = entry.SourceLabel;
            Size textSize = TextRenderer.MeasureText(g, badgeText, badgeFont, new Size(S(600), S(20)), CenterFlags);
            int badgeWidth = textSize.Width + S(18);
            RectangleF badge = new RectangleF(textX, S(57), badgeWidth, S(20));
            using (GraphicsPath badgePath = Theme.RoundedRect(badge, S(6)))
            using (SolidBrush badgeBrush = new SolidBrush(badgeBack))
            {
                g.FillPath(badgeBrush, badgePath);
            }
            TextRenderer.DrawText(g, badgeText, badgeFont, Rectangle.Round(badge), badgeFore, CenterFlags);
        }

        private string Initial(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            for (int i = 0; i < name.Length; i++)
            {
                if (char.IsLetterOrDigit(name[i])) return char.ToUpperInvariant(name[i]).ToString();
            }
            return "•";
        }

        private void GetTileColors(out Color back, out Color fore)
        {
            switch (entry.Kind)
            {
                case StartupKind.UserStartupFolder:
                case StartupKind.MachineStartupFolder:
                    back = Color.FromArgb(232, 247, 238); fore = Color.FromArgb(21, 122, 75); break;
                case StartupKind.ScheduledTask:
                    back = Color.FromArgb(255, 243, 224); fore = Color.FromArgb(161, 92, 7); break;
                default:
                    back = Color.FromArgb(233, 240, 254); fore = Color.FromArgb(37, 99, 235); break;
            }
        }

        private static void GetBadgeColors(StartupKind kind, out Color back, out Color fore)
        {
            switch (kind)
            {
                case StartupKind.UserRun:
                    back = Color.FromArgb(234, 241, 255); fore = Color.FromArgb(36, 86, 196); break;
                case StartupKind.UserStartupFolder:
                case StartupKind.MachineStartupFolder:
                    back = Color.FromArgb(232, 247, 238); fore = Color.FromArgb(20, 122, 75); break;
                case StartupKind.ScheduledTask:
                    back = Color.FromArgb(255, 243, 224); fore = Color.FromArgb(161, 92, 7); break;
                default:
                    back = Color.FromArgb(239, 242, 247); fore = Color.FromArgb(75, 91, 115); break;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (iconBitmap != null) { iconBitmap.Dispose(); iconBitmap = null; }
                if (nameFont != null) nameFont.Dispose();
                if (commandFont != null) commandFont.Dispose();
                if (badgeFont != null) badgeFont.Dispose();
                if (statusFont != null) statusFont.Dispose();
                if (letterFont != null) letterFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
