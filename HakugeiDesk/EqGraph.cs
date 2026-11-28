using System.Globalization;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using HakugeiDesk.Dac;

namespace HakugeiDesk;

/// <summary>
/// The response of the five bands. Each biquad is designed as the DAC does it (register frequency at 24 kHz, RBJ cookbook)
/// and evaluated at the stream rate, so the curve shows where the bands really play.
/// </summary>
sealed class EqGraph : FrameworkElement
{
    const double MinHz = 20, MaxHz = 20000, RangeDb = 15;
    static readonly double[] GridHz = [20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000];
    static readonly double[] GridDb = [-12, -6, 0, 6, 12];

    IReadOnlyList<EqBand> _bands = KtProtocol.FactoryBands;
    bool _eqOn;
    int _streamRate = EndpointFormat.DefaultRate;

    public void Show(IReadOnlyList<EqBand> bands, bool eqOn, int streamRate)
    {
        _bands = bands;
        _eqOn = eqOn;
        _streamRate = streamRate;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 40 || h < 30) return;
        const double left = 34, bottom = 18;
        double plotW = w - left - 6, plotH = h - bottom - 4;
        double X(double hz) => left + plotW * Math.Log(hz / MinHz) / Math.Log(MaxHz / MinHz);
        double Y(double db) => 4 + plotH * (RangeDb - Math.Clamp(db, -RangeDb, RangeDb)) / (2 * RangeDb);

        var line = (Brush)FindResource("Line");
        var faint = (Brush)FindResource("Faint");
        var gridPen = new Pen(line, 1);
        var typeface = new Typeface("Segoe UI");
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        void Label(string text, double x, double y, TextAlignment align)
        {
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10, faint, dpi) { TextAlignment = align };
            dc.DrawText(ft, new Point(x, y));
        }

        foreach (var hz in GridHz)
        {
            dc.DrawLine(gridPen, new Point(X(hz), Y(RangeDb)), new Point(X(hz), Y(-RangeDb)));
            Label(hz >= 1000 ? $"{hz / 1000:0}k" : $"{hz:0}", X(hz), h - bottom + 3, TextAlignment.Center);
        }
        foreach (var db in GridDb)
        {
            dc.DrawLine(db == 0 ? new Pen(faint, 1) : gridPen, new Point(left, Y(db)), new Point(left + plotW, Y(db)));
            Label(db > 0 ? $"+{db}" : $"{db}", left - 6, Y(db) - 7, TextAlignment.Right);
        }

        var coefficients = _bands.Select(Design).ToArray();
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            int points = (int)Math.Max(60, plotW / 2);
            for (int i = 0; i <= points; i++)
            {
                double hz = MinHz * Math.Pow(MaxHz / MinHz, i / (double)points);
                double db = _eqOn ? coefficients.Sum(c => Magnitude(c, hz)) : 0;
                var p = new Point(X(hz), Y(db));
                if (i == 0) g.BeginFigure(p, false, false); else g.LineTo(p, true, false);
            }
        }
        geometry.Freeze();
        var curve = (Brush)FindResource(_eqOn ? "Accent" : "Faint");
        dc.DrawGeometry(null, new Pen(curve, 2.2) { LineJoin = PenLineJoin.Round }, geometry);

        // A dot on each band where it plays: gain for peaks, half the gain for shelves (their -3 dB point).
        if (!_eqOn) return;
        var fill = (Brush)FindResource("Panel");
        var pen = new Pen(curve, 2);
        for (int i = 0; i < _bands.Count; i++)
        {
            var b = _bands[i];
            double hz = KtProtocol.PlayedHz(b.RegisterHz, _streamRate);
            if (hz < MinHz || hz > MaxHz) continue;
            double db = coefficients.Sum(c => Magnitude(c, hz));
            var center = new Point(X(hz), Y(db));
            dc.DrawEllipse(fill, pen, center, 8, 8);
            var n = new FormattedText((i + 1).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 10, curve, dpi);
            dc.DrawText(n, new Point(center.X - n.Width / 2, center.Y - n.Height / 2));
        }
    }

    readonly record struct Biquad(double B0, double B1, double B2, double A0, double A1, double A2);

    static Biquad Design(EqBand b)
    {
        double a = Math.Pow(10, b.GainDb / 40);
        double w0 = 2 * Math.PI * b.RegisterHz / KtProtocol.DesignRateHz;
        double cos = Math.Cos(w0), alpha = Math.Sin(w0) / (2 * Math.Max(b.Q, 0.01)), sq = 2 * Math.Sqrt(a) * alpha;
        return b.Type switch
        {
            FilterType.LowShelf => new(a * ((a + 1) - (a - 1) * cos + sq), 2 * a * ((a - 1) - (a + 1) * cos), a * ((a + 1) - (a - 1) * cos - sq),
                                       (a + 1) + (a - 1) * cos + sq, -2 * ((a - 1) + (a + 1) * cos), (a + 1) + (a - 1) * cos - sq),
            FilterType.HighShelf => new(a * ((a + 1) + (a - 1) * cos + sq), -2 * a * ((a - 1) + (a + 1) * cos), a * ((a + 1) + (a - 1) * cos - sq),
                                        (a + 1) - (a - 1) * cos + sq, 2 * ((a - 1) - (a + 1) * cos), (a + 1) - (a - 1) * cos - sq),
            _ => new(1 + alpha * a, -2 * cos, 1 - alpha * a, 1 + alpha / a, -2 * cos, 1 - alpha / a)
        };
    }

    /// <summary>Gain in dB of a biquad at <paramref name="hz"/>, with the filter running at the stream rate.</summary>
    double Magnitude(Biquad c, double hz)
    {
        var z1 = Complex.FromPolarCoordinates(1, -2 * Math.PI * hz / _streamRate);
        var z2 = z1 * z1;
        var response = (c.B0 + c.B1 * z1 + c.B2 * z2) / (c.A0 + c.A1 * z1 + c.A2 * z2);
        return 20 * Math.Log10(Math.Max(response.Magnitude, 1e-9));
    }
}
