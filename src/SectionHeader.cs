using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class SectionHeader : Control
    {
        private readonly float scale;
        private readonly Font titleFont;
        private readonly Font countFont;
        private string titleText = string.Empty;
        private string countText = string.Empty;

        public SectionHeader(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            TabStop = false;
            Size = new Size(S(640), S(28));
            titleFont = Theme.Semibold(10.25f);
            countFont = Theme.Regular(9f);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TitleText
        {
            get { return titleText; }
            set { titleText = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CountText
        {
            get { return countText; }
            set { countText = value ?? string.Empty; Invalidate(); }
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle countRect = new Rectangle(Math.Max(0, Width - S(64)), 0, S(62), Height);
            Rectangle titleRect = new Rectangle(S(2), 0, Math.Max(0, countRect.Left - S(8) - S(2)), Height);
            Theme.DrawString(g, titleText, titleFont, Theme.Text, titleRect, StringAlignment.Near, StringTrimming.EllipsisCharacter);
            Theme.DrawString(g, countText, countFont, Theme.Muted, countRect, StringAlignment.Far, StringTrimming.None);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                countFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
