using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed class ToggleSwitch : Control
    {
        private readonly Timer animationTimer;
        private bool isChecked;
        private float progress;
        private float animationFrom;
        private DateTime animationStarted;
        private const int AnimationMs = 140;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.CheckButton;
            Size = new Size(48, 26);

            animationTimer = new Timer();
            animationTimer.Interval = 15;
            animationTimer.Tick += OnAnimationTick;
        }

        public bool Checked
        {
            get { return isChecked; }
        }

        public void SetChecked(bool value, bool animate)
        {
            if (animationTimer == null) return;
            animationTimer.Stop();
            isChecked = value;
            if (animate && IsHandleCreated && Visible)
            {
                animationFrom = progress;
                animationStarted = DateTime.UtcNow;
                animationTimer.Start();
            }
            else
            {
                progress = value ? 1f : 0f;
                Invalidate();
            }
        }

        private void Toggle()
        {
            SetChecked(!isChecked, true);
            EventHandler handler = CheckedChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            float target = isChecked ? 1f : 0f;
            double elapsed = (DateTime.UtcNow - animationStarted).TotalMilliseconds;
            float t = (float)Math.Min(1.0, elapsed / AnimationMs);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            progress = animationFrom + (target - animationFrom) * eased;
            if (t >= 1f)
            {
                progress = target;
                animationTimer.Stop();
            }
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled) Toggle();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                if (Enabled) Toggle();
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float alpha = Enabled ? 1f : 0.45f;
            RectangleF track = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            track = RectangleF.Inflate(track, -1.5f, -1.5f);
            float radius = track.Height / 2f;

            if (Focused && Enabled)
            {
                RectangleF ring = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
                using (GraphicsPath ringPath = Theme.RoundedRect(ring, ring.Height / 2f))
                using (Pen ringPen = new Pen(Color.FromArgb(95, Theme.Accent), 1.5f))
                {
                    g.DrawPath(ringPen, ringPath);
                }
                track = RectangleF.Inflate(track, -1.5f, -1.5f);
                radius = track.Height / 2f;
            }

            Color trackColor = Theme.Blend(Theme.OffTrack, Theme.Accent, progress);
            if (!Enabled) trackColor = Theme.Blend(Color.FromArgb(226, 232, 240), Color.FromArgb(147, 180, 240), progress);
            using (GraphicsPath trackPath = Theme.RoundedRect(track, radius))
            using (SolidBrush trackBrush = new SolidBrush(trackColor))
            {
                g.FillPath(trackBrush, trackPath);
            }

            float pad = 3.5f;
            float knobDiameter = track.Height - pad * 2f;
            float travel = track.Width - knobDiameter - pad * 2f;
            float knobX = track.X + pad + travel * progress;
            float knobY = track.Y + pad;
            RectangleF knob = new RectangleF(knobX, knobY, knobDiameter, knobDiameter);

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb((int)(55 * alpha), 15, 23, 42)))
            {
                g.FillEllipse(shadow, knob.X, knob.Y + 1.2f, knob.Width, knob.Height);
            }
            using (SolidBrush knobBrush = new SolidBrush(Color.FromArgb((int)(255 * alpha), 255, 255, 255)))
            {
                g.FillEllipse(knobBrush, knob);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animationTimer != null)
            {
                animationTimer.Stop();
                animationTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
