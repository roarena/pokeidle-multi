using System.Text.Json;
using Microsoft.Win32;

namespace PokeIdleMulti;

internal sealed class MainForm : Form
{
    private const int Gap = 6; // space around and between slots; the gaps are the splitters

    private readonly AppSettings _settings = AppSettings.Load();
    private readonly SlotView?[] _slots = new SlotView?[AppSettings.MaxSlots];
    private readonly List<SplitContainer> _splits = [];
    private readonly Panel _host;
    private readonly ToolStrip _bar;
    private readonly ToolStripButton[] _countButtons = new ToolStripButton[AppSettings.MaxSlots];
    private readonly ToolStripDropDownButton _themeButton;
    private readonly ToolStripLabel _appIcon, _rules;
    private Theme _theme;
    private bool _building;

    public MainForm(string? selfTest)
    {
        Text = "PokeIdle Multi";
        Font = Theme.UiFont;
        using (var ico = typeof(MainForm).Assembly.GetManifestResourceStream("PokeIdleMulti.app.ico"))
            if (ico is not null) Icon = new Icon(ico);
        MinimumSize = new Size(720, 520);
        StartPosition = FormStartPosition.Manual;
        RestoreWindowBounds();

        _bar = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Dock = DockStyle.Top,
            Padding = new Padding(10, 6, 10, 6),
            Font = Theme.UiFont,
        };

        _appIcon = new ToolStripLabel(Theme.IconGame) { Font = Theme.IconFont, Margin = new Padding(0, 1, 4, 2) };
        var title = new ToolStripLabel("PokeIdle Multi") { Font = Theme.TitleFont, Margin = new Padding(0, 1, 10, 2) };
        var slotsLabel = new ToolStripLabel(S.Slots) { Margin = new Padding(4, 1, 2, 2) };
        for (int i = 0; i < AppSettings.MaxSlots; i++)
        {
            int count = i + 1;
            var b = new ToolStripButton(count.ToString())
            {
                ToolTipText = S.ShowSlots(count),
                AutoSize = false,
                Width = 28,
                Height = 26,
                Font = Theme.UiFontBold,
            };
            b.Click += (_, _) => SetSlotCount(count);
            _countButtons[i] = b;
        }

        var reloadAll = new ToolStripButton(S.ReloadAll) { ToolTipText = S.ReloadAllTip };
        reloadAll.Click += (_, _) => { foreach (var s in _slots) s?.Reload(); };
        var resetLayout = new ToolStripButton(S.ResetLayout) { ToolTipText = S.ResetLayoutTip };
        resetLayout.Click += (_, _) => { _settings.ResetLayout(); _settings.Save(); ApplyLayout(); };

        _themeButton = new ToolStripDropDownButton { Alignment = ToolStripItemAlignment.Right, ToolTipText = S.ThemeTip };
        foreach (var mode in Theme.Modes)
        {
            var item = new ToolStripMenuItem(S.ThemeName(mode)) { Tag = mode, Font = Theme.UiFont, Padding = new Padding(0, 3, 0, 3) };
            item.Click += (_, _) => { _settings.Theme = mode; _settings.Save(); ApplyTheme(); };
            _themeButton.DropDownItems.Add(item);
        }

        _rules = new ToolStripLabel(S.Rules)
        {
            Alignment = ToolStripItemAlignment.Right,
            ToolTipText = S.RulesTip,
            Margin = new Padding(0, 1, 10, 2),
        };

        _bar.Items.AddRange([_appIcon, title, new ToolStripSeparator(), slotsLabel, .. _countButtons,
            new ToolStripSeparator(), reloadAll, resetLayout, _themeButton, _rules]);

        _host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Gap) };
        _host.Resize += (_, _) => ApplyRatios();
        Controls.Add(_host);
        Controls.Add(_bar);

        _theme = Theme.Resolve(_settings.Theme);
        ApplyLayout();
        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        if (selfTest == "--selftest") Shown += async (_, _) => await RunSelfTestAsync();
        else if (selfTest == "--selftest-flush") Shown += async (_, _) => await RunFlushTestAsync();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(this, _theme.IsDark);
    }

    // ----- theme -----

    private void OnSystemPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (_settings.Theme == "System" && IsHandleCreated) BeginInvoke(ApplyTheme);
    }

    private void ApplyTheme()
    {
        _theme = Theme.Resolve(_settings.Theme);
        var t = _theme;
        SuspendLayout();
        BackColor = t.Window;
        _host.BackColor = t.Window;
        _bar.Renderer = new FlatRenderer(t);
        _bar.BackColor = t.Surface;
        foreach (ToolStripItem item in _bar.Items) item.ForeColor = t.Text;
        _appIcon.ForeColor = t.Accent;
        _rules.ForeColor = t.TextMuted;
        _themeButton.Text = S.ThemeButton(_settings.Theme);
        _themeButton.DropDown.BackColor = t.Surface;
        foreach (ToolStripMenuItem item in _themeButton.DropDownItems)
        {
            item.ForeColor = t.Text;
            item.Checked = (string)item.Tag! == _settings.Theme;
        }
        UpdateCountButtons();
        foreach (var sc in _splits) StyleSplit(sc);
        foreach (var s in _slots) s?.ApplyTheme(t);
        ResumeLayout();
        Theme.ApplyTitleBar(this, t.IsDark);
        Invalidate(true);
    }

    private void UpdateCountButtons()
    {
        for (int i = 0; i < _countButtons.Length; i++)
        {
            bool on = i + 1 == _settings.SlotCount;
            _countButtons[i].Checked = on;
            _countButtons[i].ForeColor = on ? _theme.Accent : _theme.TextMuted;
        }
    }

    private void StyleSplit(SplitContainer sc)
    {
        sc.BackColor = _theme.Window;
        sc.Panel1.BackColor = _theme.Window;
        sc.Panel2.BackColor = _theme.Window;
    }

    // ----- layout -----

    private void SetSlotCount(int n)
    {
        if (n == _settings.SlotCount) return;
        _settings.SlotCount = n;
        _settings.Save();
        ApplyLayout();
        UpdateCountButtons();
    }

    /// <summary>Slot indexes in grid order (row-major) for the current slot count.</summary>
    private int[] VisibleOrder() => _settings.Order.Where(i => i < _settings.SlotCount).ToArray();

    private void SwapSlots(int a, int b)
    {
        int ia = Array.IndexOf(_settings.Order, a), ib = Array.IndexOf(_settings.Order, b);
        if (ia < 0 || ib < 0 || ia == ib) return;
        (_settings.Order[ia], _settings.Order[ib]) = (_settings.Order[ib], _settings.Order[ia]);
        _settings.Save();
        ApplyLayout();
    }

    private SlotView Slot(int index)
    {
        if (_slots[index] is { } existing) return existing;
        var s = new SlotView(index, _settings)
        {
            OtherVisibleSlots = () => VisibleOrder().Where(i => i != index && _slots[i] is not null).Select(i => _slots[i]!),
        };
        s.SwapRequested += (a, b) => BeginInvoke(() => SwapSlots(a, b));
        s.ApplyTheme(_theme);
        return _slots[index] = s;
    }

    /// <summary>
    /// Builds the grid as nested SplitContainers: a left/right split, and a top/bottom split
    /// inside each column that has two slots. Slots are moved between containers, never
    /// recreated, so the games keep running while you rearrange or resize.
    /// </summary>
    private void ApplyLayout()
    {
        _building = true;
        SuspendLayout();
        _host.SuspendLayout();

        int n = _settings.SlotCount;
        for (int i = n; i < _slots.Length; i++)
        {
            if (_slots[i] is not { } gone) continue;
            _slots[i] = null;
            gone.Parent?.Controls.Remove(gone);
            _ = ShutDownAndDispose(gone); // flush its storage before letting go
        }

        // Detach slots before disposing the old containers, or they'd be disposed too.
        foreach (var s in _slots) s?.Parent?.Controls.Remove(s);
        _host.Controls.Clear();
        foreach (var sc in _splits) sc.Dispose();
        _splits.Clear();

        var order = VisibleOrder();
        SlotView At(int pos) => Slot(order[pos]);

        Control root;
        if (n == 1)
        {
            root = At(0);
        }
        else
        {
            // Positions: 0 top-left, 1 top-right, 2 bottom-left, 3 bottom-right.
            var cols = NewSplit(Orientation.Vertical, nameof(AppSettings.SplitX));
            cols.Panel1.Controls.Add(n >= 3 ? Column(At(0), At(2), nameof(AppSettings.SplitLeft)) : At(0));
            cols.Panel2.Controls.Add(n == 4 ? Column(At(1), At(3), nameof(AppSettings.SplitRight)) : At(1));
            root = cols;
        }
        _host.Controls.Add(root);

        _host.ResumeLayout(true);
        ResumeLayout(true);
        _building = false;
        ApplyRatios();
    }

    private static async Task ShutDownAndDispose(SlotView slot)
    {
        try { await slot.ShutdownAsync().WaitAsync(TimeSpan.FromSeconds(20)); }
        catch (TimeoutException) { }
        slot.Dispose();
    }

    private SplitContainer Column(Control top, Control bottom, string key)
    {
        var sc = NewSplit(Orientation.Horizontal, key);
        sc.Panel1.Controls.Add(top);
        sc.Panel2.Controls.Add(bottom);
        return sc;
    }

    private SplitContainer NewSplit(Orientation orientation, string key)
    {
        var sc = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = orientation,
            SplitterWidth = Gap,
            TabStop = false,
            Tag = key,
        };
        sc.SplitterMoved += (_, _) => SaveRatio(sc);
        StyleSplit(sc);
        _splits.Add(sc);
        return sc;
    }

    private double Ratio(string key) => key switch
    {
        nameof(AppSettings.SplitLeft) => _settings.SplitLeft,
        nameof(AppSettings.SplitRight) => _settings.SplitRight,
        _ => _settings.SplitX,
    };

    private static int Extent(SplitContainer sc) =>
        sc.Orientation == Orientation.Vertical ? sc.Width : sc.Height;

    /// <summary>Sets every splitter from the saved fractions (after layout changes and window resizes).</summary>
    private void ApplyRatios()
    {
        if (_building || WindowState == FormWindowState.Minimized) return;
        _building = true;
        try
        {
            // Outer split first, so the columns have their final size when we set theirs.
            foreach (var sc in _splits.OrderBy(s => (string)s.Tag! == nameof(AppSettings.SplitX) ? 0 : 1))
            {
                int extent = Extent(sc) - sc.SplitterWidth;
                if (extent < 2 * 100) continue;
                int d = (int)Math.Round(Ratio((string)sc.Tag!) * extent);
                sc.SplitterDistance = Math.Clamp(d, 100, extent - 100);
            }
        }
        catch (InvalidOperationException) { /* window too small at this instant */ }
        finally { _building = false; }
    }

    private void SaveRatio(SplitContainer sc)
    {
        if (_building || WindowState == FormWindowState.Minimized) return;
        int extent = Extent(sc) - sc.SplitterWidth;
        if (extent <= 0) return;
        double r = Math.Clamp((double)sc.SplitterDistance / extent, 0.1, 0.9);
        switch ((string)sc.Tag!)
        {
            case nameof(AppSettings.SplitLeft): _settings.SplitLeft = r; break;
            case nameof(AppSettings.SplitRight): _settings.SplitRight = r; break;
            default: _settings.SplitX = r; break;
        }
        _settings.Save();
    }

    // ----- window -----

    private void RestoreWindowBounds()
    {
        var b = _settings.WindowBounds;
        var rect = b is null ? Rectangle.Empty : new Rectangle(b[0], b[1], b[2], b[3]);
        if (rect.Width > 0 && Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(rect)))
        {
            Bounds = rect;
        }
        else
        {
            var wa = Screen.PrimaryScreen!.WorkingArea;
            Bounds = new Rectangle(wa.X + 40, wa.Y + 40, wa.Width - 80, wa.Height - 80);
        }
        if (_settings.Maximized) WindowState = FormWindowState.Maximized;
    }

    private bool _closing, _readyToClose;

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || _readyToClose) return;

        // First close request: save, hide, shut every slot's browser down cleanly (so the
        // logins in localStorage are written to disk), then close for real.
        e.Cancel = true;
        if (_closing) return;
        _closing = true;

        SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
        var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _settings.WindowBounds = [r.X, r.Y, r.Width, r.Height];
        _settings.Maximized = WindowState == FormWindowState.Maximized;
        _settings.Save();
        Hide();

        if (Environment.GetEnvironmentVariable("POKEIDLE_MULTI_FAST_EXIT") != "1") // test hook: old behaviour
        {
            // Windows gives apps only a few seconds at shutdown/logoff.
            var limit = e.CloseReason == CloseReason.WindowsShutDown ? TimeSpan.FromSeconds(4) : TimeSpan.FromSeconds(20);
            var all = Task.WhenAll(_slots.Where(s => s is not null).Select(s => s!.ShutdownAsync()));
            await Task.WhenAny(all, Task.Delay(limit));
        }
        _readyToClose = true;
        Close();
    }

    // ---------------------------------------------------------------------------------
    // --selftest: checks storage isolation, persistence, WebGL, background timers, popups
    // and that swapping slots / switching themes doesn't reload the games. Writes the
    // result to %LOCALAPPDATA%\PokeIdleMulti\selftest.json and exits. It writes only its
    // own "pim_selftest_*" keys and removes them again (except one persistence marker,
    // which the next --selftest run reads and removes). Layout and theme are restored.
    // ---------------------------------------------------------------------------------
    private async Task<List<SlotView>> WaitForSlotsAsync()
    {
        var active = _slots.Where(s => s is not null).Cast<SlotView>().ToList();
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (active.Any(s => !s.HasLoaded) && DateTime.UtcNow < deadline) await Task.Delay(500);
        await Task.Delay(5000); // let the game's scripts settle
        return active;
    }

    // --selftest-flush: writes a lot of localStorage data for 15 s (enough to make Chromium
    // delay its disk commits), then sets a marker and closes at once. Afterwards the marker
    // must be on disk. Meant for a throwaway data folder (POKEIDLE_MULTI_DATA).
    private async Task RunFlushTestAsync()
    {
        var active = await WaitForSlotsAsync();
        const string burst = """
            (function(){
              var big = 'x'.repeat(200000), n = 0;
              window.__pimFlush = setInterval(function(){ n++; localStorage.setItem('pim_flush_big', big + n); }, 500);
              return 'ok';
            })()
            """;
        foreach (var s in active) await s.ExecuteScriptAsync(burst);
        await Task.Delay(15000);
        string marker = "pimflushmarker" + DateTime.UtcNow.Ticks;
        foreach (var s in active)
            await s.ExecuteScriptAsync(
                $"clearInterval(window.__pimFlush); localStorage.removeItem('pim_flush_big'); localStorage.setItem('pim_flush_marker', '{marker}{s.Index + 1}'); 'ok'");
        Directory.CreateDirectory(AppPaths.Root);
        File.WriteAllText(AppPaths.SelfTestFile, JsonSerializer.Serialize(new { marker }));
        Close();
    }

    private async Task RunSelfTestAsync()
    {
        var active = await WaitForSlotsAsync();

        const string phase1 = """
            (function(){
              localStorage.setItem('pim_selftest_' + IDX, '1');
              document.cookie = 'pim_selftest_' + IDX + '=1; path=/; max-age=300';
              window.__pimTicks = 0; window.__pimVis = [];
              window.__pimStart = performance.now();
              setInterval(function(){ window.__pimTicks++; }, 100);
              document.addEventListener('visibilitychange', function(){ window.__pimVis.push(document.visibilityState); });
              return 'ok';
            })()
            """;
        foreach (var s in active) await s.ExecuteScriptAsync(phase1.Replace("IDX", (s.Index + 1).ToString()));

        // Rearrange, resize and re-theme: none of this may reload a game.
        var savedOrder = (int[])_settings.Order.Clone();
        var savedTheme = _settings.Theme;
        double savedX = _settings.SplitX;
        if (active.Count >= 2) SwapSlots(active[0].Index, active[^1].Index);
        _settings.SplitX = 0.7; ApplyRatios();
        _settings.Theme = _theme.IsDark ? "Light" : "Dark"; ApplyTheme();
        await Task.Delay(1500);
        _settings.Order = savedOrder; _settings.SplitX = savedX; _settings.Theme = savedTheme;
        ApplyLayout(); ApplyTheme();

        // Minimize for a while: a throttled page would fire ~1 timer/s instead of 10/s.
        WindowState = FormWindowState.Minimized;
        await Task.Delay(12000);
        WindowState = FormWindowState.Maximized;
        await Task.Delay(1500);

        const string phase2 = """
            (function(){
              var ls = Object.keys(localStorage).filter(function(k){ return k.indexOf('pim_selftest_') === 0 && k !== 'pim_selftest_persist'; });
              var ck = document.cookie.split(';').map(function(s){ return s.trim().split('=')[0]; })
                         .filter(function(k){ return k.indexOf('pim_selftest_') === 0; });
              var prev = localStorage.getItem('pim_selftest_persist');
              if (prev === null) localStorage.setItem('pim_selftest_persist', 'IDX'); else localStorage.removeItem('pim_selftest_persist');
              ls.forEach(function(k){ localStorage.removeItem(k); });
              ck.forEach(function(k){ document.cookie = k + '=; path=/; max-age=0'; });
              var c = document.createElement('canvas');
              var gl = c.getContext('webgl2') || c.getContext('webgl');
              var renderer = null;
              if (gl) { var d = gl.getExtension('WEBGL_debug_renderer_info'); renderer = d ? gl.getParameter(d.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER); }
              var survived = typeof window.__pimStart === 'number';
              var secs = survived ? (performance.now() - window.__pimStart) / 1000 : 0;
              var w = window.open('about:blank', 'pim_popup', 'width=400,height=300');
              var popupOpened = !!w, popupHasOpener = false;
              if (w) { try { popupHasOpener = w.opener === window; } catch (e) {} w.close(); }
              return { slot: IDX, url: location.href, title: document.title,
                       ownStorageKeysSeen: ls, ownCookiesSeen: ck, persistMarkerFromPreviousRun: prev,
                       pageSurvivedRelayout: survived,
                       webgl: !!gl, webglRenderer: renderer,
                       popupOpened: popupOpened, popupHasOpener: popupHasOpener,
                       timerTicksPerSec: survived ? Math.round(window.__pimTicks / secs * 10) / 10 : null,
                       visibilityChanges: window.__pimVis || null, userAgent: navigator.userAgent };
            })()
            """;
        var results = new List<object>();
        foreach (var s in active)
        {
            var json = await s.ExecuteScriptAsync(phase2.Replace("IDX", (s.Index + 1).ToString()));
            results.Add(new { headerLoginText = s.LoginText, page = JsonDocument.Parse(json).RootElement.Clone() });
        }

        Directory.CreateDirectory(AppPaths.Root);
        File.WriteAllText(AppPaths.SelfTestFile, JsonSerializer.Serialize(
            new { timeUtc = DateTime.UtcNow, slots = results }, new JsonSerializerOptions { WriteIndented = true }));
        Close();
    }
}
