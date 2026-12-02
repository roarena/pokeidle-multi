using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PokeIdleMulti;

/// <summary>One game slot: a header bar (drag handle, label, zoom, reload) and a WebView2 with its own profile.</summary>
internal sealed class SlotView : UserControl
{
    public const string GameUrl = "https://pokeidle.io/app";
    private const string DragFormat = "PokeIdleMulti.Slot";

    // Keep the game running when the window is unfocused, covered or minimized.
    // These are Chromium switches passed to this slot's browser process.
    private const string BrowserArgs =
        "--disable-background-timer-throttling " +
        "--disable-renderer-backgrounding " +
        "--disable-backgrounding-occluded-windows " +
        "--disable-features=CalculateNativeWinOcclusion,IntensiveWakeUpThrottling";

    private readonly AppSettings _settings;
    private readonly ToolStrip _bar;
    private readonly ToolStripLabel _grip, _dot, _name, _status, _zoomText, _login;
    private readonly System.Windows.Forms.Timer _loginTimer = new() { Interval = 15000 };
    private string? _savedNick;
    private readonly ToolStripDropDownButton _more;
    private readonly List<ToolStripItem> _iconButtons = [];
    private Theme _theme = Theme.Light;
    private WebView2? _web;
    private bool _disposed, _dropHighlight;

    public int Index { get; }
    public string LoginText => _login.Text ?? "";
    public bool HasLoaded { get; private set; }

    /// <summary>Asks the host to swap this slot's position with another slot (from, to).</summary>
    public event Action<int, int>? SwapRequested;

    /// <summary>Returns the other slots currently on screen, for the "Swap with" menu.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<IEnumerable<SlotView>>? OtherVisibleSlots { get; set; }

    /// <summary>The nick of this slot's saved login, or empty/null if none (yet).</summary>
    public string? SavedNick => _savedNick;

    public SlotView(int index, AppSettings settings)
    {
        Index = index;
        _settings = settings;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        Padding = new Padding(1); // 1px border, painted via BackColor
        AllowDrop = true;

        _bar = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Dock = DockStyle.Top,
            Padding = new Padding(4, 3, 6, 3),
            Font = Theme.UiFont,
            AllowDrop = true,
            CanOverflow = true,
        };

        _grip = new ToolStripLabel(Theme.IconGrip)
        {
            Font = Theme.IconFont,
            ToolTipText = S.DragTip,
            Margin = new Padding(2, 1, 0, 2),
        };
        _dot = new ToolStripLabel("●") { ForeColor = Theme.SlotColors[index], Margin = new Padding(4, 1, 0, 2) };
        _name = new ToolStripLabel(S.SlotName(index))
        {
            Font = Theme.UiFontBold,
            ToolTipText = S.DragTip,
            Margin = new Padding(2, 1, 6, 2),
        };
        foreach (var dragItem in new[] { _grip, _dot, _name })
        {
            dragItem.MouseDown += StartDrag;
            dragItem.MouseEnter += (_, _) => _bar.Cursor = Cursors.SizeAll;
            dragItem.MouseLeave += (_, _) => _bar.Cursor = Cursors.Default;
        }

        _login = new ToolStripLabel
        {
            ToolTipText = S.LoginTip,
            Margin = new Padding(0, 1, 6, 2),
        };
        _loginTimer.Tick += async (_, _) => await RefreshLoginStateAsync();
        _status = new ToolStripLabel { Alignment = ToolStripItemAlignment.Right };
        _zoomText = new ToolStripLabel
        {
            ToolTipText = S.ZoomTip,
            AutoSize = false,
            Width = 42,
            Alignment = ToolStripItemAlignment.Right,
        };
        _zoomText.Click += (_, _) => SetZoom(1.0);

        _more = new ToolStripDropDownButton(Theme.IconMore)
        {
            ToolTipText = S.More,
            ShowDropDownArrow = false,
            Alignment = ToolStripItemAlignment.Right,
        };
        _more.DropDownOpening += (_, _) => BuildMoreMenu();
        _more.DropDownItems.Add("(none)"); // placeholder so the menu opens

        // Right-aligned items are laid out right-to-left, so add them in reverse visual order.
        _bar.Items.AddRange([_grip, _dot, _name, _login,
            _more,
            IconButton(Theme.IconHome, S.HomeTip, (_, _) => GoHome()),
            IconButton(Theme.IconRefresh, S.ReloadTip, (_, _) => Reload()),
            new ToolStripSeparator { Alignment = ToolStripItemAlignment.Right },
            IconButton(Theme.IconZoomIn, S.ZoomIn, (_, _) => StepZoom(+0.1)),
            _zoomText,
            IconButton(Theme.IconZoomOut, S.ZoomOut, (_, _) => StepZoom(-0.1)),
            _status]);
        _iconButtons.Add(_grip);
        _iconButtons.Add(_more);
        _more.Font = Theme.IconFont;
        UpdateZoomText(settings.Zoom[index]);

        foreach (Control c in new Control[] { this, _bar })
        {
            c.DragEnter += OnDragOver;
            c.DragOver += OnDragOver;
            c.DragLeave += (_, _) => SetDropHighlight(false);
            c.DragDrop += OnDragDrop;
        }

        Controls.Add(_bar);
        _ = CreateWebViewAsync();
    }

    private ToolStripButton IconButton(string glyph, string tip, EventHandler click)
    {
        var b = new ToolStripButton(glyph)
        {
            Font = Theme.IconFont,
            ToolTipText = tip,
            Alignment = ToolStripItemAlignment.Right,
            Padding = new Padding(3, 0, 3, 0),
        };
        b.Click += click;
        _iconButtons.Add(b);
        return b;
    }

    private void BuildMoreMenu()
    {
        _more.DropDownItems.Clear();
        foreach (var otherSlot in OtherVisibleSlots?.Invoke() ?? [])
        {
            int other = otherSlot.Index;
            string label = otherSlot.SavedNick ?? "";
            var item = new ToolStripMenuItem(S.SwapWith(other, label));
            item.Click += (_, _) => SwapRequested?.Invoke(Index, other);
            _more.DropDownItems.Add(item);
        }
        if (_more.DropDownItems.Count > 0) _more.DropDownItems.Add(new ToolStripSeparator());
        var resetZoom = new ToolStripMenuItem(S.ResetZoom);
        resetZoom.Click += (_, _) => SetZoom(1.0);
        _more.DropDownItems.Add(resetZoom);
        var devTools = new ToolStripMenuItem(S.DevTools);
        devTools.Click += (_, _) => _web?.CoreWebView2?.OpenDevToolsWindow();
        _more.DropDownItems.Add(devTools);

        foreach (ToolStripItem i in _more.DropDownItems)
        {
            i.ForeColor = _theme.Text;
            i.Font = Theme.UiFont;
            i.Padding = new Padding(0, 3, 0, 3);
        }
        _more.DropDown.BackColor = _theme.Surface;
    }

    // ----- drag to swap -----

    private void StartDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _bar.DoDragDrop(new DataObject(DragFormat, Index), DragDropEffects.Move);
        _bar.Cursor = Cursors.Default;
    }

    private static int? DraggedSlot(DragEventArgs e) =>
        e.Data?.GetDataPresent(DragFormat) == true ? e.Data.GetData(DragFormat) as int? : null;

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var from = DraggedSlot(e);
        bool ok = from is not null && from != Index;
        e.Effect = ok ? DragDropEffects.Move : DragDropEffects.None;
        SetDropHighlight(ok);
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        SetDropHighlight(false);
        if (DraggedSlot(e) is int from && from != Index) SwapRequested?.Invoke(from, Index);
    }

    private void SetDropHighlight(bool on)
    {
        if (_dropHighlight == on) return;
        _dropHighlight = on;
        Padding = new Padding(on ? 3 : 1);
        BackColor = on ? Theme.SlotColors[Index] : _theme.Border;
        _bar.BackColor = on ? _theme.Hover : _theme.Surface;
    }

    // ----- theme -----

    public void ApplyTheme(Theme t)
    {
        _theme = t;
        BackColor = _dropHighlight ? Theme.SlotColors[Index] : t.Border;
        _bar.Renderer = new FlatRenderer(t);
        _bar.BackColor = t.Surface;
        foreach (ToolStripItem item in _bar.Items) item.ForeColor = t.Text;
        _dot.ForeColor = Theme.SlotColors[Index];
        _grip.ForeColor = t.TextMuted;
        _zoomText.ForeColor = t.TextMuted;
        _status.ForeColor = t.TextMuted;
        UpdateLoginLabel();
        if (_web is not null) _web.DefaultBackgroundColor = t.Window;
        _bar.Invalidate();
    }

    // ----- WebView2 -----

    private async Task CreateWebViewAsync()
    {
        HasLoaded = false;
        SetStatus(S.Starting);
        var web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = _theme.Window };
        _web = web;
        Controls.Add(web);
        web.BringToFront(); // fill the space below the header bar

        try
        {
            var options = new CoreWebView2EnvironmentOptions(BrowserArgs);
            var env = await CoreWebView2Environment.CreateAsync(null, AppPaths.Profile(Index), options);
            await web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            SetStatus(S.WebView2Missing);
            MessageBox.Show(
                S.WebView2MissingText,
                "PokeIdle Multi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        catch (Exception ex)
        {
            if (_disposed) return;
            SetStatus(S.FailedToStart(ex.Message));
            return;
        }
        if (_disposed || web.IsDisposed) return;

        var core = web.CoreWebView2;
        core.Settings.IsStatusBarEnabled = false;
        // Login popups (Google, Discord) use WebView2's default popup handling: they open
        // in a separate window that shares this slot's profile, keep window.opener, and can
        // close themselves when the login finishes. So no NewWindowRequested handler.

        core.NavigationStarting += (_, _) => SetStatus(S.Loading);
        core.NavigationCompleted += async (_, e) =>
        {
            HasLoaded = true;
            SetStatus(e.IsSuccess ? "" : S.LoadFailed(e.WebErrorStatus));
            await RefreshLoginStateAsync();
        };
        _loginTimer.Start();
        core.ProcessFailed += OnProcessFailed;
        web.ZoomFactorChanged += (_, _) =>
        {
            _settings.Zoom[Index] = web.ZoomFactor;
            UpdateZoomText(web.ZoomFactor);
        };

        web.ZoomFactor = _settings.Zoom[Index];
        core.Navigate(GameUrl);
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        if (_disposed) return;
        switch (e.ProcessFailedKind)
        {
            case CoreWebView2ProcessFailedKind.BrowserProcessExited:
                // The whole browser for this slot is gone: rebuild the WebView.
                SetStatus(S.BrowserRestarting);
                BeginInvoke(async () => { await Task.Delay(2000); if (!_disposed) await RecreateAsync(); });
                break;
            case CoreWebView2ProcessFailedKind.RenderProcessExited:
            case CoreWebView2ProcessFailedKind.RenderProcessUnresponsive:
                SetStatus(S.PageReloading);
                BeginInvoke(async () => { await Task.Delay(3000); if (!_disposed) Reload(); });
                break;
        }
    }

    private async Task RecreateAsync()
    {
        if (_web is not null)
        {
            Controls.Remove(_web);
            _web.Dispose();
            _web = null;
        }
        await CreateWebViewAsync();
    }

    public void Reload()
    {
        var core = _web?.CoreWebView2;
        if (core is null) return;
        // If the page never loaded (or we're on some other site), go to the game instead.
        if (core.Source.StartsWith("https://pokeidle.io", StringComparison.OrdinalIgnoreCase)) core.Reload();
        else core.Navigate(GameUrl);
    }

    public void GoHome() => _web?.CoreWebView2?.Navigate(GameUrl);

    private void StepZoom(double delta) => SetZoom(Math.Round((_web?.ZoomFactor ?? 1.0) + delta, 2));

    private void SetZoom(double z)
    {
        z = Math.Clamp(z, 0.25, 3.0);
        if (_web?.CoreWebView2 is not null) _web.ZoomFactor = z; // fires ZoomFactorChanged
    }

    // Reads only whether the game has a saved session and its nick; never the token itself.
    private const string LoginProbe = """
        (function(){
          try { var s = JSON.parse(localStorage.getItem('sessao') || 'null');
                return s && s.nick && s.token ? String(s.nick) : ''; }
          catch (e) { return ''; }
        })()
        """;

    private async Task RefreshLoginStateAsync()
    {
        var core = _web?.CoreWebView2;
        if (_disposed || core is null || !core.Source.StartsWith("https://pokeidle.io", StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            string json = await core.ExecuteScriptAsync(LoginProbe);
            _savedNick = System.Text.Json.JsonSerializer.Deserialize<string>(json) ?? "";
        }
        catch { return; }
        UpdateLoginLabel();
    }

    private void UpdateLoginLabel()
    {
        if (_disposed) return;
        bool known = _savedNick is not null, loggedIn = !string.IsNullOrEmpty(_savedNick);
        _login.Text = !known ? "" : loggedIn ? $"✓ {_savedNick}" : S.NotLoggedIn;
        _login.ForeColor = loggedIn ? (_theme.IsDark ? Color.FromArgb(74, 222, 128) : Color.FromArgb(22, 163, 74)) : _theme.TextMuted;    }

    private void UpdateZoomText(double z) => _zoomText.Text = $"{Math.Round(z * 100)}%";

    private void SetStatus(string text)
    {
        if (_disposed) return;
        if (InvokeRequired) { BeginInvoke(() => SetStatus(text)); return; }
        _status.Text = text;
    }

    /// <summary>
    /// Closes this slot's browser and waits until its processes have exited.
    /// Chromium holds localStorage writes in memory and commits them later, and the delay
    /// grows when a page writes a lot. The game keeps its login in localStorage, so exiting
    /// before the browser shuts down cleanly can lose the login. Waiting for
    /// BrowserProcessExited guarantees the data reached the disk.
    /// </summary>
    public async Task ShutdownAsync()
    {
        var web = _web;
        _web = null;
        if (web is null) return;
        var env = web.CoreWebView2?.Environment;
        if (env is null) { web.Dispose(); return; }

        var exited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        env.BrowserProcessExited += (_, _) => exited.TrySetResult();
        web.Dispose(); // closes the WebView; the browser exits once nothing uses it
        await exited.Task;
    }

    /// <summary>Runs a script in the page and returns its JSON result (used by --selftest).</summary>
    public Task<string> ExecuteScriptAsync(string script) =>
        _web?.CoreWebView2?.ExecuteScriptAsync(script) ?? Task.FromResult("null");

    protected override void Dispose(bool disposing)
    {
        _disposed = true;
        if (disposing)
        {
            _loginTimer.Dispose();
            _web?.Dispose();
        }
        base.Dispose(disposing);
    }
}
