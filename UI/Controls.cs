using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace ShutdownTimer.UI
{
    /// <summary>A rounded panel that groups controls.</summary>
    [DesignerCategory("Code")]
    internal sealed class Card : Panel
    {
        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Palette.Current.Window);
            Drawing.FillRound(e.Graphics, ClientRectangle, this.Dp(12), Palette.Current.Card, Palette.Current.Border, this.Dp(1));
        }
    }

    internal enum ButtonKind { Primary, Danger, Outline, Ghost }

    [DesignerCategory("Code")]
    internal sealed class AppButton : Button
    {
        private readonly ButtonKind _kind;
        private bool _hover;
        private bool _pressed;
        private bool _selected;

        public AppButton(ButtonKind kind)
        {
            _kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            UseMnemonic = false;
        }

        /// <summary>A symbol of the Windows icon font, drawn before the text.</summary>
        [DefaultValue("")]
        public string Icon { get; init; } = "";

        [DefaultValue(false)]
        public bool AlignRight { get; init; }

        [DefaultValue(false)]
        public bool Selected
        {
            get => _selected;
            set { _selected = value; Invalidate(); }
        }

        /// <summary>Width that the text and icon need.</summary>
        public int ContentWidth()
        {
            int text = Text.Length == 0 ? 0 : TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            int icon = Icon.Length == 0 ? 0 : this.Dp(18);
            return text + icon + (text > 0 && icon > 0 ? this.Dp(6) : 0);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; base.OnMouseDown(e); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; base.OnMouseUp(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Palette.Current;
            Graphics g = e.Graphics;
            Color surface = Drawing.SurfaceOf(this);
            g.Clear(surface);

            bool hot = Enabled && (_hover || _pressed);
            bool filled = _kind is ButtonKind.Primary or ButtonKind.Danger || _selected;
            Color fill = _kind == ButtonKind.Danger ? (hot ? p.DangerHover : p.Danger)
                : filled ? (hot ? p.AccentHover : p.Accent)
                : hot ? p.ButtonHover : surface;
            Color text = filled ? Color.White : _kind == ButtonKind.Ghost ? p.Muted : p.Text;
            if (!Enabled)
            {
                fill = p.Track;
                text = p.Muted;
            }

            Color? border = _kind == ButtonKind.Outline && !filled ? p.Border : null;
            Drawing.FillRound(g, ClientRectangle, this.Dp(8), fill, border, this.Dp(1));
            if (Focused && ShowFocusCues)
            {
                Rectangle ring = Rectangle.Inflate(ClientRectangle, -this.Dp(3), -this.Dp(3));
                Drawing.FillRound(g, ring, this.Dp(6), fill, text, this.Dp(2));
            }

            int left = Math.Max(this.Dp(4), AlignRight ? Width - ContentWidth() - this.Dp(6) : (Width - ContentWidth()) / 2);
            const TextFormatFlags Middle = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            if (Icon.Length > 0)
            {
                using var icons = new Font(Drawing.IconFont, this.Dp(15), GraphicsUnit.Pixel);
                TextRenderer.DrawText(g, Icon, icons, new Rectangle(left, 0, this.Dp(18), Height), text, Middle | TextFormatFlags.HorizontalCenter);
                left += this.Dp(24);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left - this.Dp(2), Height), text, Middle | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>A number field with a theme-aware look: type, scroll, use the arrow keys or the two arrows.</summary>
    [DesignerCategory("Code")]
    internal sealed class NumberBox : Control
    {
        private readonly TextBox _text = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center };
        private readonly System.Windows.Forms.Timer _repeat = new();
        private readonly int _maximum;
        private int _value;
        private int _hoverStep;

        public NumberBox(int maximum)
        {
            _maximum = maximum;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Dock = DockStyle.Fill;
            _text.MaxLength = maximum.ToString(CultureInfo.InvariantCulture).Length;
            _text.Text = "00";
            _text.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
            _text.KeyDown += (_, e) =>
            {
                if (e.KeyCode is not (Keys.Up or Keys.Down)) return;
                Step(e.KeyCode == Keys.Up ? 1 : -1);
                e.Handled = true;
            };
            _text.TextChanged += (_, _) => ReadText();
            _text.GotFocus += (_, _) => { Invalidate(); BeginInvoke(_text.SelectAll); };
            _text.LostFocus += (_, _) => { ShowValue(); Invalidate(); };
            _text.MouseWheel += (_, e) =>
            {
                Step(Math.Sign(e.Delta));
                ((HandledMouseEventArgs)e).Handled = true;
            };
            _repeat.Tick += (_, _) => { _repeat.Interval = 70; Step(_hoverStep); };
            Controls.Add(_text);
        }

        public event EventHandler? ValueChanged;

        [DefaultValue(0)]
        public int Value
        {
            get => _value;
            set { SetValue(value); ShowValue(); }
        }

        internal TextBox Input => _text;

        public void ApplyTheme()
        {
            _text.BackColor = Palette.Current.Card;
            _text.ForeColor = Palette.Current.Text;
            Invalidate();
        }

        public void SetAccessibleName(string name) => _text.AccessibleName = name;

        private int ArrowsLeft => Width - this.Dp(30);

        private void Step(int by)
        {
            int count = _maximum + 1;
            Value = (_value + by + count) % count;
        }

        private void SetValue(int value)
        {
            value = Math.Clamp(value, 0, _maximum);
            if (value == _value) return;
            _value = value;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ReadText()
        {
            // Pasted text can hold anything; what is not a number counts as zero.
            int typed = int.TryParse(_text.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
            SetValue(typed);
            if (typed > _maximum)
            {
                ShowValue();
                _text.SelectionStart = _text.TextLength;
            }
        }

        private void ShowValue()
        {
            string text = _value.ToString("00", CultureInfo.InvariantCulture);
            if (_text.Text != text) _text.Text = text;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int left = this.Dp(10);
            _text.SetBounds(left, (Height - _text.Height) / 2, ArrowsLeft - left, _text.Height);
        }

        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PerformLayout(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHover(e.X < ArrowsLeft ? 0 : e.Y < Height / 2 ? 1 : -1);
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); SetHover(0); }

        private void SetHover(int step)
        {
            if (step == _hoverStep) return;
            _hoverStep = step;
            if (step == 0) _repeat.Stop();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _text.Focus();
            if (e.Button != MouseButtons.Left || _hoverStep == 0) return;
            Step(_hoverStep);
            _repeat.Interval = 400;
            _repeat.Start();
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _repeat.Stop(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Palette.Current;
            Graphics g = e.Graphics;
            g.Clear(Drawing.SurfaceOf(this));
            bool focused = _text.Focused;
            Drawing.FillRound(g, ClientRectangle, this.Dp(8), p.Card, focused ? p.Accent : p.Border, this.Dp(focused ? 2 : 1));
            DrawArrow(g, 1, Height / 2f - this.Dp(9));
            DrawArrow(g, -1, Height / 2f + this.Dp(9));
        }

        private void DrawArrow(Graphics g, int step, float y)
        {
            float x = ArrowsLeft + this.Dp(13), w = this.Dp(5), h = this.Dp(5) / 2f * step;
            using var pen = new Pen(_hoverStep == step ? Palette.Current.Accent : Palette.Current.Muted, this.Dp(2))
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round,
            };
            g.DrawLines(pen, [new PointF(x - w, y + h), new PointF(x, y - h), new PointF(x + w, y + h)]);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _repeat.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>The countdown, in a ring that empties as the shutdown approaches.</summary>
    [DesignerCategory("Code")]
    internal sealed class CountdownRing : Control
    {
        private string _caption = "";
        private double _fraction = 1;

        public CountdownRing()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Dock = DockStyle.Fill;
            AccessibleRole = AccessibleRole.StaticText;
        }

        /// <summary>Space inside the ring that the time may take.</summary>
        internal int InnerWidth => Math.Min(Width, Height) - this.Dp(2 * 12 + 2 + 16);

        public void Display(string time, string caption, double fraction)
        {
            fraction = Math.Clamp(fraction, 0, 1);
            if (time == Text && caption == _caption && fraction == _fraction) return;
            Text = time;
            AccessibleName = $"{time} {caption}";
            _caption = caption;
            _fraction = fraction;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = Palette.Current;
            Graphics g = e.Graphics;
            g.Clear(Drawing.SurfaceOf(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float width = this.Dp(12);
            float size = Math.Min(Width, Height) - width - this.Dp(2);
            var ring = new RectangleF((Width - size) / 2, (Height - size) / 2, size, size);
            using (var track = new Pen(p.Track, width)) g.DrawEllipse(track, ring);
            if (_fraction > 0)
            {
                using var bar = new Pen(p.Accent, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(bar, ring, -90, (float)(360 * _fraction));
            }

            const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            using var small = new Font(Drawing.TextFont, Font.SizeInPoints * 0.42F);
            int middle = Height / 2;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, middle + this.Dp(18)), p.Text, Center | TextFormatFlags.Bottom);
            TextRenderer.DrawText(g, _caption, small, new Rectangle(0, middle + this.Dp(20), Width, middle), p.Muted, Center | TextFormatFlags.Top);
        }
    }
}
