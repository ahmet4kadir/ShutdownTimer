using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using ShutdownTimer.Core;

namespace ShutdownTimer.UI
{
    internal sealed record Palette(
        bool IsDark, Color Window, Color Card, Color Border, Color Text, Color Muted,
        Color Accent, Color AccentHover, Color Danger, Color DangerHover, Color ButtonHover, Color Track,
        Color ErrorText, Color SuccessText)
    {
        public static readonly Palette Light = new(false,
            Window: Hex(0xF5F6FA), Card: Hex(0xFFFFFF), Border: Hex(0xD5D9E3), Text: Hex(0x1B1F2A), Muted: Hex(0x5B6275),
            Accent: Hex(0x4F46E5), AccentHover: Hex(0x4338CA), Danger: Hex(0xD92D3A), DangerHover: Hex(0xB91C2B),
            ButtonHover: Hex(0xE9EBF3), Track: Hex(0xE1E4EE), ErrorText: Hex(0xB91C2B), SuccessText: Hex(0x137A43));

        public static readonly Palette Dark = new(true,
            Window: Hex(0x15171E), Card: Hex(0x1F222C), Border: Hex(0x3A3F4F), Text: Hex(0xF1F3F9), Muted: Hex(0xA4ABBD),
            Accent: Hex(0x5B5FEF), AccentHover: Hex(0x6F73F5), Danger: Hex(0xD6323F), DangerHover: Hex(0xE5484D),
            ButtonHover: Hex(0x2B2F3C), Track: Hex(0x2E3240), ErrorText: Hex(0xFF8A90), SuccessText: Hex(0x5FD497));

        /// <summary>The colours in use; every control of the app paints with these.</summary>
        public static Palette Current { get; private set; } = Light;

        public static void Use(ThemeMode mode) => Current = mode switch
        {
            ThemeMode.Dark => Dark,
            ThemeMode.Light => Light,
            _ => WindowsUsesDarkApps() ? Dark : Light,
        };

        private static bool WindowsUsesDarkApps() => Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

        private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
    }

    internal static class Drawing
    {
        public const string TextFont = "Segoe UI";
        public const string BoldFont = "Segoe UI Semibold";
        public const string IconFont = "Segoe MDL2 Assets";

        public static int Dp(this Control control, int value) => (int)Math.Round(value * control.DeviceDpi / 96.0);

        /// <summary>The colour behind a control: that of the card it sits on, or of the window.</summary>
        public static Color SurfaceOf(Control control)
        {
            for (Control? parent = control.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent is Card) return Palette.Current.Card;
            }
            return Palette.Current.Window;
        }

        public static void FillRound(Graphics g, Rectangle bounds, int radius, Color fill, Color? border = null, float width = 1)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float inset = width / 2;
            var r = new RectangleF(bounds.X + inset, bounds.Y + inset, bounds.Width - width, bounds.Height - width);
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            using var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
            if (border is { } color)
            {
                using var pen = new Pen(color, width);
                g.DrawPath(pen, path);
            }
        }

        public static void UseDarkTitleBar(Form form, bool dark)
        {
            int value = dark ? 1 : 0;
            // Not supported before Windows 10 2004; the title bar then keeps its colour.
            _ = DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }

    /// <summary>Colours of the language and theme menus.</summary>
    internal sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new Colors()) => RoundedEdges = false;

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Palette.Current.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            using var font = new Font(Drawing.IconFont, 9F);
            TextRenderer.DrawText(e.Graphics, "\uE73E", font, new Rectangle(0, 0, e.ImageRectangle.Right + e.ImageRectangle.X, e.Item.Height),
                Palette.Current.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private sealed class Colors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Palette.Current.Card;
            public override Color ImageMarginGradientBegin => Palette.Current.Card;
            public override Color ImageMarginGradientMiddle => Palette.Current.Card;
            public override Color ImageMarginGradientEnd => Palette.Current.Card;
            public override Color MenuBorder => Palette.Current.Border;
            public override Color MenuItemBorder => Palette.Current.ButtonHover;
            public override Color MenuItemSelected => Palette.Current.ButtonHover;
            public override Color MenuItemSelectedGradientBegin => Palette.Current.ButtonHover;
            public override Color MenuItemSelectedGradientEnd => Palette.Current.ButtonHover;
        }
    }
}
