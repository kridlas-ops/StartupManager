using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class PillButton : Control
    {
        private bool isSelected;
        private bool hover;
        private bool pressed;
        private string badgeText;
        private Color accent = Theme.Accent;
        private Color hoverColor = Theme.AccentHover;
        private Color selectedBack = Theme.Accent;
        private Color selectedFore = Color.White;
        private Color normalFore = Theme.Muted;
        private bool outlined;

        public event EventHandler Selected;

        public PillButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Theme.Background;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = Theme.Semibold(9.5f);
            AccessibleRole = AccessibleRole.PushButton;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsSelected
        {
            get { return isSelected; }
            set { isSelected = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string BadgeText
        {
            get { return badgeText; }
            set { badgeText = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Outlined
        {
            get { return outlined; }
            set { outlined = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color AccentColor
        {
            get { return accent; }
            set
            {
                accent = value;
                hoverColor = Theme.Blend(value, Color.Black, 0.12f);
                if (outlined)
                {
                    normalFore = value;
                    selectedBack = Color.White;
                    selectedFore = value;
                }
                Invalidate();
            }
        }

        public void SetColors(Color normal, Color back, Color fore)
        {
            normalFore = normal;
            selectedBack = back;
            selectedFore = fore;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            EventHandler handler = Selected;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            if (pressed) rect = new RectangleF(1f, 1.5f, Width - 2f, Height - 2f);

            if (isSelected)
            {
                Color back = outlined ? Theme.Card : (hover ? hoverColor : selectedBack);
                using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                using (SolidBrush brush = new SolidBrush(back))
                {
                    g.FillPath(brush, path);
                }
                if (outlined)
                {
                    using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                    using (Pen pen = new Pen(accent, 1.5f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
            else if (outlined)
            {
                if (hover)
                {
                    using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(17, accent)))
                    {
                        g.FillPath(brush, path);
                    }
                }
                using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                using (Pen pen = new Pen(hover ? Theme.Blend(Theme.Border, accent, 0.4f) : Theme.Border, 1f))
                {
                    g.DrawPath(pen, path);
                }
            }
            else if (hover)
            {
                using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(13, Theme.Text)))
                {
                    g.FillPath(brush, path);
                }
            }

            if (isSelected && !outlined && hover)
            {
                using (GraphicsPath path = Theme.RoundedRect(rect, Height / 2f - 0.5f))
                using (SolidBrush brush = new SolidBrush(hoverColor))
                {
                    g.FillPath(brush, path);
                }
            }

            if (Focused)
            {
                RectangleF ring = RectangleF.Inflate(rect, 2.5f, 2.5f);
                using (GraphicsPath path = Theme.RoundedRect(ring, ring.Height / 2f))
                using (Pen pen = new Pen(Color.FromArgb(120, isSelected ? accent : Theme.Muted), 1.5f))
                {
                    g.DrawPath(pen, path);
                }
            }

            Color fore = isSelected ? selectedFore : (hover ? Theme.Text : normalFore);
            if (!Enabled) fore = Theme.Faint;

            string text = Text ?? string.Empty;
            if (string.IsNullOrEmpty(badgeText))
            {
                Theme.DrawString(g, text, Font, fore, ClientRectangle, StringAlignment.Center, StringTrimming.EllipsisCharacter);
            }
            else
            {
                int badgeW = (int)Math.Ceiling(g.MeasureString(badgeText, Font).Width) + 10;
                int total = (int)Math.Ceiling(g.MeasureString(text, Font).Width) + 6 + badgeW;
                int startX = (Width - total) / 2;
                Rectangle textRect = new Rectangle(startX, 0, total - badgeW - 6, Height);
                Theme.DrawString(g, text, Font, fore, textRect, StringAlignment.Near, StringTrimming.None);
                RectangleF badgeRect = new RectangleF(startX + total - badgeW, (Height - Font.Height - 3) / 2f, badgeW, Font.Height + 3);
                Color badgeBack = isSelected && !outlined ? Color.FromArgb(46, 255, 255, 255) : Color.FromArgb(18, Theme.Text);
                Color badgeFore = isSelected && !outlined ? Color.White : (hover ? Theme.Text : Theme.Muted);
                using (GraphicsPath path = Theme.RoundedRect(badgeRect, badgeRect.Height / 2f))
                using (SolidBrush brush = new SolidBrush(badgeBack))
                {
                    g.FillPath(brush, path);
                }
                Theme.DrawString(g, badgeText, Font, badgeFore, Rectangle.Round(badgeRect), StringAlignment.Center, StringTrimming.None);
            }
        }
    }
}
