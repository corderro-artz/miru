namespace Vaporsoft.Miru.Views;

/// <summary>Preserves distinct wheel notches but turns a stream of fractional touchpad deltas into a single page turn.</summary>
internal sealed class WheelSteps
{
    /// <summary>Time of the previous wheel event.</summary>
    private ulong _last;

    /// <summary>Accumulated distance in the current gesture.</summary>
    private double _sum;

    /// <summary>Whether this gesture has produced high-resolution deltas.</summary>
    private bool _fractional;

    /// <summary>Whether the current gesture already changed page.</summary>
    private bool _turned;

    /// <summary>Returns +1 for advancing, -1 for reversing, or zero while accumulating or coasting.</summary>
    /// <param name="delta">The signed wheel delta.</param>
    /// <param name="timestamp">Monotonic input milliseconds.</param>
    /// <returns>The requested page step.</returns>
    internal int Step(double delta, ulong timestamp)
    {
        if (timestamp - _last > 180 || (_sum != 0 && Math.Sign(delta) != Math.Sign(_sum)))
        {
            (_sum, _fractional, _turned) = (0, false, false);
        }

        _last = timestamp;
        _fractional |= delta != Math.Truncate(delta);
        if (!_fractional)
        {
            // A touchpad can start with a whole notch before sending its fractional tail.
            // Still allow each subsequent whole wheel notch until we actually observe a fraction.
            _sum = delta;
            _turned = true;
            return -Math.Sign(delta);
        }

        _sum += delta;
        if (_turned || Math.Abs(_sum) < 0.8)
        {
            return 0;
        }

        _turned = true;
        return -Math.Sign(delta);
    }
}
