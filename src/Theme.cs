using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PokeIdleMulti;

internal sealed record Theme(
    string Name,
    bool IsDark,
    Color Window,        // app background, gaps and splitters
    Color Surface,       // bars
    Color Hover,
    Color Pressed,
    Color Border,
    Color Text,
    Color TextMuted,
    Color Accent,
    Color Input)
{
    public static readonly Theme Light = new("Light", false,
        Window: Hex("#E9EBEF"), Surface: Hex("#FFFFFF"), Hover: Hex("#EEF0F3"), Pressed: Hex("#E1E4E9"),
        Border: Hex("#D9DCE2"), Text: Hex("#1A1C20"), TextMuted: Hex("#6B7280"), Accent: Hex("#2563EB"),
        Input: Hex("#F4F5F7"));

    public static readonly Theme Dark = new("Dark", true,
        Window: Hex("#0F1115"), Surface: Hex("#1A1D23"), Hover: Hex("#262A32"), Pressed: Hex("#30353F"),
        Border: Hex("#2C313A"), Text: Hex("#E8EAED"), TextMuted: Hex("#8B919C"), Accent: Hex("#60A5FA"),
        Input: Hex("#13161B"));

    /// <summary>One colour per slot, so accounts are easy to tell apart.</summary>
    public static readonly Color[] SlotColors =
        [Hex("#3B82F6"), Hex("#22C55E"), Hex("#F59E0B"), Hex("#EC4899")];

    public static readonly string[] Modes = ["System", "Light", "Dark"];

    public static Theme Resolve(string mode) => mode switch
    {
        "Light" => Light,
        "Dark" => Dark,
        _ => SystemUsesDark() ? Dark : Light,
    };

    public static bool SystemUsesDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    private static Color Hex(string s) => ColorTranslator.FromHtml(s);

    // ----- fonts -----

    public static readonly Font UiFont = MakeFont(["Segoe UI Variable Text", "Segoe UI"], 9f, FontStyle.Regular);
    public static readonly Font UiFontBold = MakeFont(["Segoe UI Variable Text", "Segoe UI"], 9f, FontStyle.Bold);
    public static readonly Font TitleFont = MakeFont(["Segoe UI Variable Display", "Segoe UI"], 10.5f, FontStyle.Bold);
    /// <summary>Windows 11 icon font, falling back to the Windows 10 one.</summary>
    public static readonly Font IconFont = MakeFont(["Segoe Fluent Icons", "Segoe MDL2 Assets"], 10f, FontStyle.Regular);

    private static Font MakeFont(string[] families, float size, FontStyle style)
    {
        var installed = FontFamily.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var name = families.FirstOrDefault(installed.Contains) ?? SystemFonts.MessageBoxFont!.FontFamily.Name;
        return new Font(name, size, style);
    }

    // Icon glyphs (Segoe Fluent Icons / MDL2 Assets code points).
    public const string IconRefresh = "";
    public const string IconHome = "";
    public const string IconZoomOut = "";
    public const string IconZoomIn = "";
    public const string IconMore = "";
    public const string IconGrip = "";
    public const string IconGame = "";
    public const string IconInfo = "";

    // ----- title bar -----

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Dark or light title bar (Windows 10 20H1+ / 11).</summary>
    public static void ApplyTitleBar(Form form, bool dark)
    {
        if (!form.IsHandleCreated) return;
        int v = dark ? 1 : 0;
        DwmSetWindowAttribute(form.Handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref v, sizeof(int));
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        if (d <= 0 || r.Width < d || r.Height < d) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>Flat ToolStrip renderer: plain surfaces, rounded hover pills, rounded input boxes.</summary>
internal sealed class FlatRenderer : ToolStripRenderer
{
    private readonly Theme _t;
    private readonly bool _bottomBorder;

    public FlatRenderer(Theme theme, bool bottomBorder = true)
    {
        _t = theme;
        _bottomBorder = bottomBorder;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var bg = new SolidBrush(_t.Surface);
        e.Graphics.FillRectangle(bg, e.AffectedBounds);

        // Rounded frames around text boxes (the boxes themselves are borderless).
        if (e.ToolStrip is ToolStripDropDown) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (ToolStripItem item in e.ToolStrip.Items)
        {
            if (item is not ToolStripTextBox tb || !item.Visible) continue;
            var r = tb.Bounds;
            var box = new RectangleF(r.X - 1, r.Y + 2, r.Width + 2, r.Height - 4);
            using var path = Theme.RoundRect(box, 5);
            using var fill = new SolidBrush(_t.Input);
            using var pen = new Pen(tb.Focused ? _t.Accent : _t.Border);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(pen, path);
        }
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripDropDown dd)
        {
            using var pen = new Pen(_t.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, dd.Width - 1, dd.Height - 1);
            return;
        }
        if (!_bottomBorder) return;
        using var line = new Pen(_t.Border);
        e.Graphics.DrawLine(line, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
    }

    private void Pill(Graphics g, ToolStripItem item, Rectangle r)
    {
        bool on = item.Pressed || (item is ToolStripButton { Checked: true });
        if (!on && !item.Selected) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var box = new RectangleF(r.X + 1, r.Y + 3, r.Width - 2, r.Height - 6);
        using var path = Theme.RoundRect(box, 5);
        using var b = new SolidBrush(item is ToolStripButton { Checked: true } ? _t.Pressed : item.Pressed ? _t.Pressed : _t.Hover);
        g.FillPath(b, path);
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) =>
        Pill(e.Graphics, e.Item, new Rectangle(Point.Empty, e.Item.Size));

    protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) =>
        Pill(e.Graphics, e.Item, new Rectangle(Point.Empty, e.Item.Size));

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var box = new RectangleF(3, 1, e.Item.Width - 6, e.Item.Height - 2);
        using var path = Theme.RoundRect(box, 4);
        using var b = new SolidBrush(_t.Hover);
        e.Graphics.FillPath(b, path);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        using var b = new SolidBrush(_t.Accent);
        var r = e.ImageRectangle;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(b, r.X + r.Width / 2 - 3, r.Y + r.Height / 2 - 3, 6, 6);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(_t.Border);
        var r = new Rectangle(Point.Empty, e.Item.Size);
        if (e.Vertical)
        {
            int x = r.Width / 2;
            e.Graphics.DrawLine(pen, x, r.Top + 7, x, r.Bottom - 7);
        }
        else
        {
            int y = r.Height / 2;
            e.Graphics.DrawLine(pen, r.Left + 8, y, r.Right - 8, y);
        }
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = _t.TextMuted;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (!e.Item.Enabled) e.TextColor = _t.TextMuted;
        base.OnRenderItemText(e);
    }
}
