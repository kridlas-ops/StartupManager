using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class EmptyState : Control
    {
        private readonly float scale;
        private readonly Font titleFont;
        private readonly Font subtitleFont;
        private string titleText = "Здесь пока пусто";
        private string subtitleText = "Программы, добавленные в автозагрузку, появятся в этом списке.";

        public EmptyState(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            TabStop = false;
            titleFont = Theme.Semibold(12.5f);
            subtitleFont = Theme.Regular(9.5f);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TitleText
        {
            get { return titleText; }
            set { titleText = value ?? string.Empty; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SubtitleText
        {
            get { return subtitleText; }
            set { subtitleText = value ?? string.Empty; Invalidate(); }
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

            int circle = S(72);
            int titleH = S(28);
            int subtitleH = S(24);
            int gap = S(16);
            int total = circle + gap + titleH + S(2) + subtitleH;
            int top = Math.Max(S(20), (Height - total) / 2 - S(16));
            int centerX = Width / 2;

            RectangleF circleRect = new RectangleF(centerX - circle / 2f, top, circle, circle);
            using (SolidBrush fill = new SolidBrush(Theme.AccentSoft))
            {
                g.FillEllipse(fill, circleRect);
            }

            float boxW = S(30), boxH = S(32);
            RectangleF box = new RectangleF(centerX - boxW / 2f, top + (circle - boxH) / 2f, boxW, boxH);
            using (GraphicsPath path = Theme.RoundedRect(box, S(6)))
            using (Pen pen = new Pen(Theme.Accent, S(2)))
            {
                g.DrawPath(pen, path);
            }
            using (SolidBrush dot = new SolidBrush(Theme.Accent))
            using (Pen line = new Pen(Theme.Accent, S(2)))
            {
                line.StartCap = LineCap.Round;
                line.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++)
                {
                    float y = box.Top + S(9) + i * S(7);
                    g.FillEllipse(dot, box.Left + S(7) - S(1.5f), y - S(1.5f), S(3), S(3));
                    g.DrawLine(line, box.Left + S(13), y, box.Right - S(6), y);
                }
            }

            Rectangle titleRect = new Rectangle(S(24), top + circle + gap, Width - S(48), titleH);
            Theme.DrawString(g, titleText, titleFont, Theme.Text, titleRect, StringAlignment.Center, StringTrimming.EllipsisCharacter);
            Rectangle subtitleRect = new Rectangle(S(24), titleRect.Bottom + S(2), Width - S(48), subtitleH);
            Theme.DrawString(g, subtitleText, subtitleFont, Theme.Muted, subtitleRect, StringAlignment.Center, StringTrimming.EllipsisCharacter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                subtitleFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
