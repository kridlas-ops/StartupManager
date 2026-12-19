using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace StartupManagerApp
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(243, 245, 249);
        public static readonly Color Card = Color.White;
        public static readonly Color CardHover = Color.FromArgb(250, 251, 253);
        public static readonly Color Border = Color.FromArgb(226, 231, 239);
        public static readonly Color Text = Color.FromArgb(23, 31, 45);
        public static readonly Color Muted = Color.FromArgb(104, 116, 134);
        public static readonly Color Faint = Color.FromArgb(148, 160, 177);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentSoft = Color.FromArgb(233, 240, 254);
        public static readonly Color OffTrack = Color.FromArgb(203, 213, 225);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color SuccessSoft = Color.FromArgb(231, 247, 237);

        private static readonly string RegularFamily = PickFamily("Segoe UI");
        private static readonly string SemiboldFamily = PickFamily("Segoe UI Semibold", "Segoe UI Variable Display", "Segoe UI");

        public static Font Regular(float size)
        {
            return new Font(RegularFamily, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font Bold(float size)
        {
            return new Font(RegularFamily, size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static Font Semibold(float size)
        {
            return new Font(SemiboldFamily, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        private static string PickFamily(params string[] names)
        {
            try
            {
                foreach (string name in names)
                {
                    foreach (FontFamily family in FontFamily.Families)
                    {
                        if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase)) return family.Name;
                    }
                }
            }
            catch { }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0) return path;
            float max = Math.Min(rect.Width, rect.Height) / 2f;
            if (radius > max) radius = max;
            if (radius <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = radius * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color from, Color to, float amount)
        {
            if (amount < 0f) amount = 0f;
            if (amount > 1f) amount = 1f;
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }

        public static void DrawString(Graphics g, string text, Font font, Color color, Rectangle bounds,
            StringAlignment alignment, StringTrimming trimming)
        {
            using (StringFormat format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.Alignment = alignment;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = trimming;
                using (SolidBrush brush = new SolidBrush(color))
                {
                    g.DrawString(text ?? string.Empty, font, brush, bounds, format);
                }
            }
        }
    }
}
