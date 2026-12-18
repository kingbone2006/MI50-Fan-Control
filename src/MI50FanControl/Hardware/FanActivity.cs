namespace MI50FanControl.Hardware;

public enum FanState { Observing, Unconfirmed, NoSensor, Running, Stopped, SignalLost, Stall }

// Passive observation only. A tachometer cannot prove whether a fan is plugged in.
internal sealed class FanActivity
{
    private long? _firstSample;
    private long? _withoutRpmSince;
    private int _positiveSamples;
    internal bool Confirmed { get; private set; }
    internal FanState State { get; private set; } = FanState.Observing;
    internal float? Rpm { get; private set; }

    internal void Sample(float? value, bool hasSensor, float? commandedPwm, long now)
    {
        _firstSample ??= now;
        Rpm = hasSensor && value is >= 0 and < float.PositiveInfinity ? value : null;
        if (Rpm > 0)
        {
            _withoutRpmSince = null;
            if (!Confirmed && ++_positiveSamples >= 2) Confirmed = true;
            State = Confirmed ? FanState.Running : FanState.Observing;
            return;
        }

        _positiveSamples = 0;
        if (!Confirmed)
        {
            State = now - _firstSample.Value < 5000 ? FanState.Observing :
                hasSensor ? FanState.Unconfirmed : FanState.NoSensor;
            return;
        }

        // Only warn for the channel this application actually commanded.
        if (commandedPwm >= 30) _withoutRpmSince ??= now;
        else _withoutRpmSince = null;
        State = now - _withoutRpmSince >= 5000 ? FanState.Stall :
            Rpm.HasValue ? FanState.Stopped : FanState.SignalLost;
    }

    internal void Released()
    {
        _withoutRpmSince = null;
        if (State == FanState.Stall) State = Rpm.HasValue ? FanState.Stopped : FanState.SignalLost;
    }
}
