using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class SearchBox : Control
    {
        private const int EmSetCueBanner = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly float scale;
        private readonly TextBox input;
        private readonly Font inputFont;
        private readonly string placeholder;
        private bool hover;
        private bool focused;

        public event EventHandler QueryChanged;

        public string Query
        {
            get { return input.Text == null ? string.Empty : input.Text.Trim(); }
        }

        public SearchBox(float scale, string placeholder)
        {
            this.scale = scale;
            this.placeholder = placeholder ?? string.Empty;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
            TabStop = false;

            inputFont = Theme.Regular(9.5f);
            input = new TextBox();
            input.BorderStyle = BorderStyle.None;
            input.BackColor = Theme.Card;
            input.ForeColor = Theme.Text;
            input.Font = inputFont;
            input.AutoSize = false;
            input.AccessibleName = "Поиск по названию";
            input.TextChanged += delegate
            {
                EventHandler handler = QueryChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            };
            input.GotFocus += delegate { focused = true; Invalidate(); };
            input.LostFocus += delegate { focused = false; Invalidate(); };
            input.MouseEnter += delegate { hover = true; Invalidate(); };
            input.MouseLeave += delegate { UpdateHover(); };
            input.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape && input.TextLength > 0)
                {
                    input.Clear();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(input);
        }

        private int S(float value)
        {
            return (int)Math.Round(value * scale);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (input.IsHandleCreated)
            {
                SendMessage(input.Handle, EmSetCueBanner, (IntPtr)1, placeholder);
            }
            else
            {
                input.HandleCreated += delegate
                {
                    SendMessage(input.Handle, EmSetCueBanner, (IntPtr)1, placeholder);
                };
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInput();
        }

        private void LayoutInput()
        {
            if (input == null) return;
            int inset = S(10);
            int inputHeight = Math.Max(S(18), inputFont.Height + S(4));
            int y = (Height - inputHeight) / 2;
            input.Bounds = new Rectangle(inset, y, Math.Max(S(20), Width - inset * 2), inputHeight);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); UpdateHover(); }

        private void UpdateHover()
        {
            bool inside = ClientRectangle.Contains(PointToClient(Cursor.Position));
            if (hover == inside) return;
            hover = inside;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            input.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundedRect(rect, S(8)))
            using (SolidBrush fill = new SolidBrush(Theme.Card))
            {
                g.FillPath(fill, path);
                Color borderColor = focused
                    ? Theme.Accent
                    : (hover ? Theme.Blend(Theme.Border, Theme.Accent, 0.38f) : Theme.Border);
                using (Pen border = new Pen(borderColor, focused ? 1.5f : 1f))
                {
                    g.DrawPath(border, path);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (inputFont != null) inputFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
