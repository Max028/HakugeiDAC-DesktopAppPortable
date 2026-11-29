using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using HakugeiDesk.Dac;

namespace HakugeiDesk;

public partial class MainWindow : Window
{
    readonly DacController _dac = new((IDacTransport?)SimulatedDac.FromCommandLine() ?? new HidDacTransport());
    readonly BandEditor[] _bands = new BandEditor[KtProtocol.BandCount];
    readonly SliderCommit _globalGain;
    bool _updating, _renderQueued, _exiting;

    public MainWindow()
    {
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(L.Ietf);
        Themes.Apply(Themes.ResolveDark(_dac.Theme)); // before the window's resources are first resolved
        InitializeComponent();
        ThemeGlyph.Text = Themes.IsDark ? MoonGlyph : SunGlyph;
        LangCode.Text = L.Code.ToUpperInvariant();

        for (int i = 0; i < _bands.Length; i++)
        {
            var editor = _bands[i] = new BandEditor(i);
            editor.Card.Margin = new Thickness(7, 0, 7, 0);
            editor.Commit += (index, band) => _dac.SetBand(index, band);
            editor.Preview += RenderGraph;
            BandsHost.Children.Add(editor.Card);
        }

        _globalGain = new SliderCommit(GlobalGainSlider, () => _updating, v => _dac.SetGlobalGain(v));
        GlobalGainSlider.ValueChanged += (_, _) => GlobalGainText.Text = GainDb((int)GlobalGainSlider.Value);

        _dac.Changed += QueueRender;
        SourceInitialized += (_, _) =>
        {
            UseRoundedCorners();
            UseDarkFrame(Themes.IsDark);
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(OnWindowMessage);
        };
        StateChanged += (_, _) => UpdateChromeState();
        Activated += (_, _) => TitleContent.Opacity = 1;
        Deactivated += (_, _) => TitleContent.Opacity = 0.5;
        Loaded += (_, _) => { Render(); _dac.Start(); };
        Closing += OnClosing;
        Closed += (_, _) => _dac.Dispose();
    }

    void QueueRender()
    {
        if (_renderQueued) return;
        _renderQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { _renderQueued = false; Render(); });
    }

    void Render()
    {
        var s = _dac.State;
        bool ready = s.Ready;
        _updating = true;
        try
        {
            StatusDot.Fill = Brush(ready ? "Ok" : s.Found ? "Accent" : "Faint");
            StatusText.Text = ready && !s.Saving ? L.Connected : s.Status;
            FirmwareText.Text = ready && s.Firmware.Length > 0 ? L.F(L.Firmware, s.Firmware) : "";
            ModelNote.Visibility = s.IsSimulation ? Visibility.Visible : Visibility.Collapsed;

            bool usable = ready && !s.Saving;
            DeviceControls.IsEnabled = usable;
            DeviceControls.Opacity = ready ? 1 : 0.55;
            BandsHost.IsEnabled = usable;
            BandsHost.Opacity = ready ? 1 : 0.55;

            EqSwitch.IsChecked = s.Dac?.EqOn == true;

            int? step = s.Dac?.GlobalGainStep;
            GlobalGainSlider.IsEnabled = step != null;
            if (!_globalGain.IsBusy) GlobalGainSlider.Value = step ?? KtProtocol.GlobalGainDefaultStep;
            GlobalGainText.Text = ready ? (step == null ? "?" : GainDb((int)GlobalGainSlider.Value)) : "—";
            GlobalGainNote.Text = ready && step == null ? L.GlobalGainUnknown : L.GlobalGainHint;

            if (s.Dac != null)
                for (int i = 0; i < _bands.Length; i++) _bands[i].ShowDevice(s.Dac.Bands[i], s.StreamRate);

            StreamText.Text = L.F(s.StreamRateKnown ? L.StreamNote : L.StreamNoteAssumed,
                (s.StreamRate / 1000.0).ToString("0.###", CultureInfo.InvariantCulture));

            MemoryText.Text = !ready ? "—" : s.Saving ? L.Saving : s.Dirty ? L.Unsaved : s.StoredVerified ? L.AllSaved : L.NoChanges;
            MemoryDot.Fill = Brush(!ready ? "Faint" : s.Saving || s.Dirty ? "Accent" : s.StoredVerified ? "Ok" : "Faint");
            // Always offered: the working memory may hold an EQ from an earlier session that was never saved.
            SaveButton.IsEnabled = usable;
            FlatButton.IsEnabled = usable && !s.Dac!.IsFlat;

            ErrorBanner.Visibility = s.Error is null ? Visibility.Collapsed : Visibility.Visible;
            ErrorText.Text = s.Error ?? "";
        }
        finally { _updating = false; }
        RenderGraph();
    }

    /// <summary>The response of what is on screen, so a band being dragged is previewed before it reaches the DAC.</summary>
    void RenderGraph()
    {
        var s = _dac.State;
        bool editing = _bands.Any(b => b.IsBusy);
        Graph.Show(_bands.Select(b => b.Current).ToArray(), s.Ready && (s.Dac!.EqOn || editing), s.StreamRate);
    }

    static string GainDb(int step)
    {
        double db = KtProtocol.GlobalGainDb(step);
        return (db > 0 ? "+" : "") + db.ToString("0.0", CultureInfo.InvariantCulture) + " dB";
    }

    Brush Brush(string key) => (Brush)FindResource(key);

    // ---- control events ---------------------------------------------------------------------------

    /// <summary>Checked/Unchecked rather than Click, so the keyboard and UI Automation (Toggle) reach the DAC too.</summary>
    void EqSwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (!_updating) _dac.SetEq(EqSwitch.IsChecked == true);
    }
    void Save_Click(object sender, RoutedEventArgs e) => _ = _dac.SaveAsync();
    void Flat_Click(object sender, RoutedEventArgs e) => _dac.ResetBands();
    void DismissError_Click(object sender, RoutedEventArgs e) => _dac.ClearError();

    /// <summary>Unsaved changes live only in the DAC's working memory: offer to keep them before quitting.</summary>
    async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_exiting) return;
        var s = _dac.State;
        if (s.Saving) { e.Cancel = true; return; } // never cut a save short
        if (!s.Dirty) return;
        e.Cancel = true;
        var answer = MessageBox.Show(this, L.QuitUnsavedText, L.QuitUnsavedTitle, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Cancel) return;
        if (answer == MessageBoxResult.Yes && !await _dac.SaveAsync()) return; // the error stays on screen
        _exiting = true;
        Close();
    }

    public static MenuItem MenuEntry(object header, bool isChecked, Action onClick, bool checkable = true)
    {
        // IsCheckable only selects the choice circle in the template; the click handler owns the state.
        var item = new MenuItem { Header = header, IsChecked = isChecked, IsCheckable = checkable, StaysOpenOnClick = false };
        item.Checked += (_, _) => item.IsChecked = isChecked;
        item.Unchecked += (_, _) => item.IsChecked = isChecked;
        item.Click += (_, _) => onClick();
        return item;
    }

    // ---- language ---------------------------------------------------------------------------------

    // Language names are shown in their own language, so they stay readable whatever is selected.
    static readonly (string Code, string Name)[] LanguageNames =
        [("en", "English"), ("fr", "Français"), ("de", "Deutsch"), ("it", "Italiano"),
         ("pt", "Português (Brasil)"), ("es", "Español"), ("zh", "简体中文"), ("ja", "日本語")];

    void Language_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = LangButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Add(string code, object header) => menu.Items.Add(MenuEntry(header, _dac.Language == code, () => ChangeLanguage(code)));
        Add("", L.SystemLanguage);
        menu.Items.Add(new Separator());
        foreach (var (code, name) in LanguageNames)
            Add(code, new TextBlock { Text = name, Language = System.Windows.Markup.XmlLanguage.GetLanguage(code) });
        menu.IsOpen = true;
    }

    /// <summary>Strings are resolved once at startup, so a new language takes effect by restarting the app.</summary>
    void ChangeLanguage(string code)
    {
        if (code == _dac.Language || _dac.State.Dirty || _dac.State.Saving || !_dac.SetLanguage(code)) return;
        var start = new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        // Drop a forced --lang so the new choice wins.
        foreach (var arg in Environment.GetCommandLineArgs().Skip(1))
            if (!arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(arg);
        _exiting = true;
        Close(); // releases the DAC before the new instance opens it
        System.Diagnostics.Process.Start(start);
    }

    // ---- theme ------------------------------------------------------------------------------------

    const string SunGlyph = "", MoonGlyph = "";

    void Theme_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = ThemeButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var (choice, name) in new[] { ("", L.ThemeSystem), ("light", L.ThemeLight), ("dark", L.ThemeDark) })
        {
            if (choice == "light") menu.Items.Add(new Separator());
            menu.Items.Add(MenuEntry(name, _dac.Theme == choice, () =>
            {
                if (choice != _dac.Theme && _dac.SetTheme(choice)) ApplyTheme();
            }));
        }
        menu.IsOpen = true;
    }

    /// <summary>Applies the chosen theme at once: every colour is a DynamicResource, the graph and the frame are redrawn.</summary>
    void ApplyTheme()
    {
        bool dark = Themes.ResolveDark(_dac.Theme);
        if (dark == Themes.IsDark) return;
        Themes.Apply(dark);
        ThemeGlyph.Text = dark ? MoonGlyph : SunGlyph;
        UseDarkFrame(dark);
        Render();
        Graph.InvalidateVisual();
    }

    /// <summary>Follows Windows when it switches between light and dark app mode (only with the "system" choice).</summary>
    IntPtr OnWindowMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_SETTINGCHANGE = 0x001A;
        if (msg == WM_SETTINGCHANGE && _dac.Theme == "" && lParam != IntPtr.Zero &&
            Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
            Dispatcher.BeginInvoke(ApplyTheme);
        return IntPtr.Zero;
    }

    /// <summary>The window border and shadow drawn by Windows follow the theme too.</summary>
    void UseDarkFrame(bool dark)
    {
        int value = dark ? 1 : 0; // DWMWA_USE_IMMERSIVE_DARK_MODE
        DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref value, sizeof(int));
    }

    // ---- integrated title bar ---------------------------------------------------------------------

    void UseRoundedCorners()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int round = 2; // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND
        DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
    }

    void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    void Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    void UpdateChromeState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        // A maximized custom-chrome window overhangs the screen by its resize frame; pad it back in.
        double frame = SystemParameters.WindowNonClientFrameThickness.Left;
        Root.Margin = maximized ? new Thickness(frame) : new Thickness(0);
        MaxButton.Content = maximized ? "" : "";
        MaxButton.ToolTip = maximized ? L.Restore : L.Maximize;
        System.Windows.Automation.AutomationProperties.SetName(MaxButton, (string)MaxButton.ToolTip);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
