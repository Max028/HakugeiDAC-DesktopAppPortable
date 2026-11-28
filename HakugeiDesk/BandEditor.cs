using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using HakugeiDesk.Dac;

namespace HakugeiDesk;

/// <summary>
/// The card of one EQ band: filter type, played frequency, gain and Q. Edits are previewed at once and sent to the
/// DAC when the slider settles; values read back from the DAC replace them only while the user is not editing.
/// </summary>
sealed class BandEditor
{
    const int Steps = 1000; // slider positions of the logarithmic frequency and Q scales
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    readonly int _index;
    readonly Slider _freq, _gain, _q;
    readonly TextBlock _freqText, _gainText, _qText, _typeText, _shelfNote;
    readonly SliderCommit[] _commits;
    /// <summary>The last band read from the DAC.</summary>
    EqBand _band;
    /// <summary>The band being edited: each slider changes only its own field, so untouched values keep their exact register.</summary>
    EqBand _edit;
    FilterType _type;
    int _rate = EndpointFormat.DefaultRate;
    bool _updating;

    public ContentControl Card { get; }
    /// <summary>The user settled on new values: write them to the DAC.</summary>
    public event Action<int, EqBand>? Commit;
    /// <summary>The values on screen changed: redraw the response.</summary>
    public event Action? Preview;

    public BandEditor(int index)
    {
        _index = index;
        _band = _edit = KtProtocol.FactoryBands[index];
        _type = _band.Type;

        _typeText = new TextBlock();
        var typeButton = new Button { Style = Resource<Style>("ChipBtn"), Content = _typeText };
        typeButton.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, L.FilterTypeName);
        typeButton.Click += (_, _) => ShowTypes(typeButton);
        DockPanel.SetDock(typeButton, Dock.Right);
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        header.Children.Add(typeButton);
        header.Children.Add(new TextBlock { Text = L.F(L.Band, index + 1), Style = Resource<Style>("Title"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center });

        _freq = NewSlider(0, Steps, 1, 10);
        _gain = NewSlider(-KtProtocol.PeakGainLimit, KtProtocol.PeakGainLimit, 5, 5);
        _q = NewSlider(0, Steps, 1, 10);
        _shelfNote = new TextBlock { Text = L.ShelfLimits, Style = Resource<Style>("Hint"), Margin = new Thickness(0, 4, 0, 0) };

        var body = new StackPanel();
        body.Children.Add(header);
        body.Children.Add(Parameter(L.Frequency, _freq, out _freqText));
        body.Children.Add(Parameter(L.Gain, _gain, out _gainText));
        body.Children.Add(Parameter(L.QName, _q, out _qText));
        body.Children.Add(_shelfNote);
        Card = new ContentControl { Style = Resource<Style>("Card"), Padding = new Thickness(14, 12, 14, 12), Content = body };

        _commits = [.. new[] { _freq, _gain, _q }.Select(s => new SliderCommit(s, () => _updating, _ => Commit?.Invoke(_index, Current)))];
        void OnUserChange(Slider slider, Func<double, EqBand> apply) => slider.ValueChanged += (_, e) =>
        {
            if (_updating) return;
            _edit = apply(e.NewValue);
            ShowTexts();
            Preview?.Invoke();
        };
        OnUserChange(_freq, v => _edit with { RegisterHz = KtProtocol.RegisterFor(HzAt(v), _rate) });
        OnUserChange(_gain, v => _edit with { GainTenths = (int)Math.Round(v) });
        OnUserChange(_q, v => _edit with { QMilli = QAt(v) });
        ApplyType(_type);
        ShowValues(_band);
    }

    public bool IsBusy => _commits.Any(c => c.IsBusy);

    /// <summary>The band as edited, in register units.</summary>
    public EqBand Current => KtProtocol.Clamp(_edit with { Type = _type });

    /// <summary>Shows what the DAC holds, unless the user is editing this band.</summary>
    public void ShowDevice(EqBand band, int streamRate)
    {
        if (IsBusy) return;
        if (band == _band && _type == band.Type && streamRate == _rate) return;
        _rate = streamRate;
        _band = band;
        ApplyType(band.Type);
        ShowValues(band);
    }

    void ShowTypes(FrameworkElement anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var (type, name) in new[] { (FilterType.Peak, L.TypePeak), (FilterType.LowShelf, L.TypeLowShelf), (FilterType.HighShelf, L.TypeHighShelf) })
        {
            bool selected = type == _type;
            menu.Items.Add(MainWindow.MenuEntry(name, selected, () =>
            {
                if (selected) return;
                var band = Current;
                ApplyType(type);
                ShowValues(KtProtocol.Clamp(band with { Type = type }));
                Preview?.Invoke();
                Commit?.Invoke(_index, Current);
            }));
        }
        menu.IsOpen = true;
    }

    /// <summary>Sets the slider ranges of a filter type (shelves are limited to what plays as drawn).</summary>
    void ApplyType(FilterType type)
    {
        _type = type;
        _typeText.Text = type switch { FilterType.LowShelf => L.TypeLowShelf, FilterType.HighShelf => L.TypeHighShelf, _ => L.TypePeak };
        _updating = true;
        try
        {
            int limit = KtProtocol.GainLimit(type);
            _gain.Minimum = -limit;
            _gain.Maximum = limit;
        }
        finally { _updating = false; }
        _shelfNote.Visibility = KtProtocol.IsShelf(type) ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowValues(EqBand band)
    {
        _edit = band;
        _updating = true;
        try
        {
            _freq.Value = PositionOfHz(KtProtocol.PlayedHz(band.RegisterHz, _rate));
            _gain.Value = band.GainTenths;
            var (qMin, qMax) = KtProtocol.QRange(_type);
            _q.Value = Math.Round(Steps * Math.Log(Math.Clamp(band.QMilli, qMin, qMax) / (double)qMin) / Math.Log(qMax / (double)qMin));
        }
        finally { _updating = false; }
        ShowTexts();
    }

    void ShowTexts()
    {
        var band = Current;
        double hz = KtProtocol.PlayedHz(band.RegisterHz, _rate);
        _freqText.Text = hz >= 1000 ? (hz / 1000).ToString(hz >= 10000 ? "0.0" : "0.00", Inv) + " kHz" : hz.ToString("0", Inv) + " Hz";
        _gainText.Text = (band.GainTenths > 0 ? "+" : "") + band.GainDb.ToString("0.0", Inv) + " dB";
        _qText.Text = band.Q.ToString("0.00", Inv);
    }

    double HzAt(double position)
    {
        var (min, max) = KtProtocol.PlayedRange(_rate);
        return min * Math.Pow(max / min, position / Steps);
    }

    double PositionOfHz(double hz)
    {
        var (min, max) = KtProtocol.PlayedRange(_rate);
        return Math.Round(Steps * Math.Log(Math.Clamp(hz, min, max) / min) / Math.Log(max / min));
    }

    int QAt(double position)
    {
        var (qMin, qMax) = KtProtocol.QRange(_type);
        return (int)Math.Round(qMin * Math.Pow(qMax / (double)qMin, position / Steps));
    }

    static StackPanel Parameter(string label, Slider slider, out TextBlock value)
    {
        value = new TextBlock { Style = Resource<Style>("Value") };
        DockPanel.SetDock(value, Dock.Right);
        var row = new DockPanel();
        row.Children.Add(value);
        row.Children.Add(new TextBlock { Text = label, Style = Resource<Style>("Label") });
        slider.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, label);
        var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        panel.Children.Add(row);
        panel.Children.Add(slider);
        return panel;
    }

    static Slider NewSlider(double min, double max, double tick, double small) => new()
    {
        Style = Resource<Style>("PlainSlider"), Minimum = min, Maximum = max, TickFrequency = tick, SmallChange = small, LargeChange = small * 4
    };

    static T Resource<T>(string key) => (T)Application.Current.FindResource(key);
}
