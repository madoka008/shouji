using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal class PillButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public Color FillColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public Color TextColor { get; set; }
        public Color BorderColor { get; set; }
        public Color DisabledFillColor { get; set; }
        public Color DisabledTextColor { get; set; }
        public int CornerRadius { get; set; }
        public float BorderWidth { get; set; }

        public PillButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Font = Theme.ButtonFont;
            FillColor = Color.Transparent;
            HoverColor = Theme.HoverSoft;
            PressedColor = Theme.Border;
            TextColor = Theme.Text;
            BorderColor = Color.Transparent;
            DisabledFillColor = Color.Transparent;
            DisabledTextColor = Theme.DisabledText;
            CornerRadius = 10;
            BorderWidth = 0f;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // AllPaintingInWmPaint 下背景必须自己清掉，否则缩放或重绘时会留下旧像素。
            Color parentColor = Parent != null ? Parent.BackColor : Theme.Bg;
            g.Clear(parentColor.A == 255 ? parentColor : Theme.Bg);
            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(0f, Width - 1f), Math.Max(0f, Height - 1f));

            Color fill = FillColor;
            Color text = TextColor;
            Color border = BorderColor;
            if (!Enabled)
            {
                fill = DisabledFillColor.A == 0 && FillColor.A == 0 ? Color.Transparent : DisabledFillColor;
                text = DisabledTextColor;
                border = Color.Transparent;
            }
            else if (_pressed)
            {
                fill = PressedColor.A == 0 ? HoverColor : PressedColor;
            }
            else if (_hover)
            {
                fill = HoverColor.A == 0 ? FillColor : HoverColor;
            }

            if (fill.A > 0)
                Theme.FillRounded(g, rect, CornerRadius, fill);
            if (border.A > 0 && BorderWidth > 0f)
                Theme.DrawRounded(g, rect, CornerRadius, border, BorderWidth);

            TextFormatFlags flags = TextFormatFlags.SingleLine
                                    | TextFormatFlags.VerticalCenter
                                    | TextFormatFlags.HorizontalCenter
                                    | TextFormatFlags.NoPrefix
                                    | TextFormatFlags.EndEllipsis
                                    | TextFormatFlags.NoPadding;
            Rectangle textRect = new Rectangle(5, 0, Math.Max(0, Width - 10), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, text, flags);

            if (Focused && ShowFocusCues)
            {
                RectangleF cue = new RectangleF(2.5f, 2.5f, Math.Max(0f, Width - 6f), Math.Max(0f, Height - 6f));
                using (Pen pen = new Pen(Color.FromArgb(140, text), 1f))
                {
                    pen.DashStyle = DashStyle.Dot;
                    using (GraphicsPath path = Theme.RoundedPath(cue, Math.Max(1f, CornerRadius - 2)))
                        g.DrawPath(pen, path);
                }
            }
        }
    }

    internal static class ButtonStyles
    {
        public static void Primary(PillButton button)
        {
            button.FillColor = Theme.Accent;
            button.HoverColor = Theme.AccentHover;
            button.PressedColor = Theme.AccentDark;
            button.TextColor = Color.White;
            button.BorderColor = Color.Transparent;
            button.DisabledFillColor = Theme.DisabledBg;
            button.DisabledTextColor = Theme.DisabledText;
        }

        public static void Soft(PillButton button)
        {
            button.FillColor = Theme.AccentSoft;
            button.HoverColor = Theme.AccentSoftHover;
            button.PressedColor = Theme.SelectionBorder;
            button.TextColor = Theme.AccentDark;
            button.BorderColor = Color.Transparent;
            button.DisabledFillColor = Theme.DisabledBg;
            button.DisabledTextColor = Theme.DisabledText;
        }

        public static void Ghost(PillButton button)
        {
            button.FillColor = Color.Transparent;
            button.HoverColor = Theme.HoverSoft;
            button.PressedColor = Theme.Border;
            button.TextColor = Theme.Text;
            button.BorderColor = Color.Transparent;
            button.DisabledFillColor = Color.Transparent;
            button.DisabledTextColor = Theme.DisabledText;
        }

        public static void Danger(PillButton button)
        {
            button.FillColor = Color.Transparent;
            button.HoverColor = Theme.DangerSoft;
            button.PressedColor = Color.FromArgb(248, 214, 208);
            button.TextColor = Theme.Danger;
            button.BorderColor = Color.Transparent;
            button.DisabledFillColor = Color.Transparent;
            button.DisabledTextColor = Theme.DisabledText;
        }

        public static void Chip(PillButton button, bool active)
        {
            if (active)
            {
                button.FillColor = Theme.AccentSoft;
                button.HoverColor = Theme.AccentSoftHover;
                button.PressedColor = Theme.SelectionBorder;
                button.TextColor = Theme.AccentDark;
            }
            else
            {
                button.FillColor = Color.Transparent;
                button.HoverColor = Theme.HoverSoft;
                button.PressedColor = Theme.Border;
                button.TextColor = Theme.Muted;
            }
            button.BorderColor = Color.Transparent;
            button.DisabledFillColor = Color.Transparent;
            button.DisabledTextColor = Theme.DisabledText;
            button.Invalidate();
        }

        public static PillButton MakePrimary(string text, Font font)
        {
            PillButton button = new PillButton();
            button.Text = text;
            button.Font = font;
            button.CornerRadius = 11;
            Primary(button);
            return button;
        }

        public static PillButton MakeGhost(string text, Font font)
        {
            PillButton button = new PillButton();
            button.Text = text;
            button.Font = font;
            button.CornerRadius = 10;
            Ghost(button);
            return button;
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        private int _cornerRadius = 12;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                UpdateRegion();
                Invalidate();
            }
        }

        public Color BorderColor { get; set; }
        public float BorderWidth { get; set; }

        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Surface;
            BorderColor = Theme.Border;
            BorderWidth = 1f;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0)
                return;
            Theme.RoundControlRegion(this, _cornerRadius);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            base.OnPaint(e);
            if (BorderColor.A == 0 || BorderWidth <= 0f)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(0f, Width - 1f), Math.Max(0f, Height - 1f));
            Theme.DrawRounded(e.Graphics, rect, _cornerRadius, BorderColor, BorderWidth);
        }
    }

    internal sealed class EmptyStateControl : Control
    {
        private static readonly Font TitleFont = Theme.Font(12.5f, FontStyle.Bold);
        private string _title = string.Empty;
        private string _subtitle = string.Empty;

        public EmptyStateControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
        }

        public void SetMessage(string title, string subtitle)
        {
            _title = title ?? string.Empty;
            _subtitle = subtitle ?? string.Empty;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = ClientSize.Width;
            float h = ClientSize.Height;
            float iconD = Math.Max(64f, Math.Min(w, h) * 0.23f);
            float cx = w / 2f;
            float cy = h / 2f - h * 0.11f;

            using (SolidBrush halo = new SolidBrush(Color.FromArgb(252, 239, 231)))
                g.FillEllipse(halo, cx - iconD * 0.58f, cy - iconD * 0.58f, iconD * 1.16f, iconD * 1.16f);

            float pw = iconD * 0.38f;
            float ph = iconD * 0.50f;
            RectangleF paper = new RectangleF(cx - pw / 2f, cy - ph / 2f, pw, ph);
            Theme.FillRounded(g, paper, pw * 0.14f, Color.White);
            using (Pen outline = new Pen(Theme.Accent, Math.Max(2f, iconD * 0.027f)))
            {
                outline.LineJoin = LineJoin.Round;
                using (GraphicsPath path = Theme.RoundedPath(paper, pw * 0.14f))
                    g.DrawPath(outline, path);
                float lx = paper.X + pw * 0.22f;
                float rx = paper.Right - pw * 0.22f;
                g.DrawLine(outline, lx, paper.Y + ph * 0.34f, rx, paper.Y + ph * 0.34f);
                g.DrawLine(outline, lx, paper.Y + ph * 0.54f, rx, paper.Y + ph * 0.54f);
                g.DrawLine(outline, lx, paper.Y + ph * 0.74f, lx + (rx - lx) * 0.62f, paper.Y + ph * 0.74f);
            }
            using (Pen pencil = new Pen(Theme.AccentDark, Math.Max(3f, iconD * 0.04f)))
            {
                pencil.StartCap = LineCap.Round;
                pencil.EndCap = LineCap.Round;
                g.DrawLine(pencil, cx + pw * 0.12f, cy + ph * 0.36f, cx + pw * 0.72f, cy - ph * 0.30f);
            }

            int maxTextWidth = Math.Max(80, ClientSize.Width - 80);
            Size titleSize = TextRenderer.MeasureText(g, _title, TitleFont,
                new Size(maxTextWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            int titleY = (int)(cy + iconD * 0.72f) + 4;
            Rectangle titleRect = new Rectangle(0, titleY, ClientSize.Width, titleSize.Height + 4);
            TextRenderer.DrawText(g, _title, TitleFont, titleRect, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int subY = titleY + titleSize.Height + 11;
            Size subSize = TextRenderer.MeasureText(g, _subtitle, Theme.SmallFont,
                new Size(maxTextWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            Rectangle subRect = new Rectangle(0, subY, ClientSize.Width, subSize.Height + 4);
            TextRenderer.DrawText(g, _subtitle, Theme.SmallFont, subRect, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class NoteListItem
    {
        public Note Note { get; private set; }

        public NoteListItem(Note note)
        {
            Note = note;
        }

        public override string ToString()
        {
            return Note.Text;
        }
    }
}
