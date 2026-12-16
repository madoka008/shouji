using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShouJi.App
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(247, 244, 238);
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceSoft = Color.FromArgb(252, 250, 246);
        public static readonly Color WarmWhite = Color.FromArgb(255, 252, 247);
        public static readonly Color Text = Color.FromArgb(42, 37, 32);
        public static readonly Color Muted = Color.FromArgb(133, 124, 112);
        public static readonly Color Subtle = Color.FromArgb(176, 167, 155);
        public static readonly Color Border = Color.FromArgb(234, 227, 216);
        public static readonly Color Accent = Color.FromArgb(217, 102, 61);
        public static readonly Color AccentHover = Color.FromArgb(199, 86, 50);
        public static readonly Color AccentDark = Color.FromArgb(172, 73, 42);
        public static readonly Color AccentSoft = Color.FromArgb(252, 237, 229);
        public static readonly Color AccentSoftHover = Color.FromArgb(249, 228, 217);
        public static readonly Color Selection = Color.FromArgb(253, 244, 238);
        public static readonly Color SelectionBorder = Color.FromArgb(239, 198, 180);
        public static readonly Color HoverSoft = Color.FromArgb(251, 247, 241);
        public static readonly Color Success = Color.FromArgb(62, 137, 101);
        public static readonly Color Danger = Color.FromArgb(190, 75, 63);
        public static readonly Color DangerSoft = Color.FromArgb(253, 235, 232);
        public static readonly Color DisabledBg = Color.FromArgb(243, 239, 233);
        public static readonly Color DisabledText = Color.FromArgb(178, 169, 158);

        public static readonly Font BodyFont = Font(9.5f, FontStyle.Regular);
        public static readonly Font BodyBold = Font(9.5f, FontStyle.Bold);
        public static readonly Font SmallFont = Font(8.5f, FontStyle.Regular);
        public static readonly Font SmallBold = Font(8.5f, FontStyle.Bold);
        public static readonly Font TinyFont = Font(8f, FontStyle.Regular);
        public static readonly Font TitleFont = Font(16f, FontStyle.Bold);
        public static readonly Font SectionTitleFont = Font(10.5f, FontStyle.Bold);
        public static readonly Font EditorFont = Font(12.2f, FontStyle.Regular);
        public static readonly Font CaptureFont = Font(13.5f, FontStyle.Regular);
        public static readonly Font ButtonFont = Font(9.5f, FontStyle.Regular);
        public static readonly Font ButtonBold = Font(9.5f, FontStyle.Bold);

        public static Font Font(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundedPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float max = Math.Min(rect.Width, rect.Height) / 2f;
            float r = Math.Max(0f, Math.Min(radius, max));
            if (r < 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
        {
            if (color.A == 0)
                return;
            using (GraphicsPath path = RoundedPath(rect, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }

        public static void DrawRounded(Graphics g, RectangleF rect, float radius, Color color, float width)
        {
            if (color.A == 0 || width <= 0f)
                return;
            using (GraphicsPath path = RoundedPath(rect, radius))
            using (Pen pen = new Pen(color, width))
                g.DrawPath(pen, path);
        }

        public static void RoundControlRegion(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0)
                return;
            using (GraphicsPath path = RoundedPath(new RectangleF(0, 0, control.Width, control.Height), radius))
            {
                Region old = control.Region;
                control.Region = new Region(path);
                if (old != null)
                    old.Dispose();
            }
        }

        public static void DrawBrandMark(Graphics g, RectangleF rect)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FillRounded(g, rect, Math.Min(rect.Width, rect.Height) * 0.28f, Accent);
            RectangleF paper = new RectangleF(
                rect.X + rect.Width * 0.27f,
                rect.Y + rect.Height * 0.20f,
                rect.Width * 0.46f,
                rect.Height * 0.60f);
            FillRounded(g, paper, Math.Min(paper.Width, paper.Height) * 0.14f, Color.FromArgb(255, 250, 243));
            using (Pen linePen = new Pen(Accent, Math.Max(1.2f, rect.Width * 0.055f)))
            {
                linePen.StartCap = LineCap.Round;
                linePen.EndCap = LineCap.Round;
                float lx = paper.X + paper.Width * 0.20f;
                float rx = paper.Right - paper.Width * 0.20f;
                float[] ys = new float[] { 0.30f, 0.51f, 0.72f };
                for (int i = 0; i < ys.Length; i++)
                {
                    float y = paper.Y + paper.Height * ys[i];
                    g.DrawLine(linePen, lx, y, i == 1 ? paper.X + paper.Width * 0.68f : rx, y);
                }
            }
        }
    }

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.DrawBrandMark(e.Graphics, new RectangleF(0, 0, Width, Height));
        }
    }
}
