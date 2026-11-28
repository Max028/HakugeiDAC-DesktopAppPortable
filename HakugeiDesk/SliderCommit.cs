using System.Windows.Controls;
using System.Windows.Threading;

namespace HakugeiDesk;

/// <summary>
/// Sends a slider's value once the user settles (debounced, and never mid-drag), and reports when the
/// slider must not be overwritten by device read-back.
/// </summary>
sealed class SliderCommit
{
    readonly Slider _slider;
    readonly Action<int> _commit;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    DateTime _holdUntil;
    bool _armed;

    public SliderCommit(Slider slider, Func<bool> isProgrammatic, Action<int> commit)
    {
        _slider = slider;
        _commit = commit;
        _timer.Tick += (_, _) =>
        {
            if (_slider.IsMouseCaptureWithin) return; // still dragging
            _timer.Stop();
            _armed = false;
            _holdUntil = DateTime.UtcNow.AddMilliseconds(900); // let the device read-back catch up
            _commit((int)Math.Round(_slider.Value));
        };
        slider.ValueChanged += (_, _) =>
        {
            if (isProgrammatic()) return;
            _armed = true;
            _timer.Stop();
            _timer.Start();
        };
        slider.PreviewMouseWheel += (_, e) =>
        {
            _slider.Value += Math.Sign(e.Delta) * _slider.SmallChange;
            e.Handled = true;
        };
    }

    public bool IsBusy => _armed || _slider.IsMouseCaptureWithin || DateTime.UtcNow < _holdUntil;
}
