using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class AdminBadge : Control
    {
        private readonly float scale;
        private readonly Font font;
        private bool isAdmin;

        public AdminBadge(float scale, bool isAdmin)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            TabStop = false;
            font = Theme.Semibold(8.25f);
            SetState(isAdmin);
        }

        private int S(float value) { return (int)Math.Round(value * scale); }

        public void SetState(bool admin)
        {
            isAdmin = admin;
            string text = admin ? "Права администратора" : "Без прав администратора";
            Size textSize = TextRenderer.MeasureText(text, font, new Size(S(400), S(30)),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            Size = new Size(textSize.Width + S(34), S(26));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Color back = isAdmin ? Theme.SuccessSoft : Color.FromArgb(255, 243, 224);
            Color fore = isAdmin ? Theme.Success : Color.FromArgb(161, 92, 7);
            string text = isAdmin ? "Права администратора" : "Без прав администратора";

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
            using (SolidBrush brush = new SolidBrush(back))
            {
                g.FillPath(brush, path);
            }
            int dot = S(6);
            using (SolidBrush dotBrush = new SolidBrush(fore))
            {
                g.FillEllipse(dotBrush, S(11), (Height - dot) / 2f, dot, dot);
            }
            Rectangle textRect = new Rectangle(S(22), 0, Width - S(28), Height);
            TextRenderer.DrawText(g, text, font, textRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) font.Dispose();
            base.Dispose(disposing);
        }
    }
}
