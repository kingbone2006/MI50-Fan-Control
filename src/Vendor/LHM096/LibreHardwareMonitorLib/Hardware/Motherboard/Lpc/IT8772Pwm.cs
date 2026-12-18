// SPDX-License-Identifier: MPL-2.0
using System;
using System.IO;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc;

// IT8772E has separate mode and 8-bit duty registers (Linux hwmon it87, FEAT_NEWER_AUTOPWM).
// Caller holds the ISA mutex. Never cache or replay another header's enable bit.
internal sealed class IT8772Pwm
{
    private readonly (byte Mode, byte Duty, bool Enabled)?[] _saved = new (byte, byte, bool)?[3];
    private readonly Func<byte, byte> _read;
    private readonly Action<byte, byte> _write;

    public IT8772Pwm(Func<byte, byte> read, Action<byte, byte> write)
    {
        _read = read;
        _write = write;
    }

    public void Apply(int index, byte? duty)
    {
        if ((uint)index >= 3) throw new ArgumentOutOfRangeException(nameof(index));
        const byte main = 0x13;
        byte mode = (byte)(0x15 + index);
        byte speed = (byte)(0x63 + 8 * index);
        int mask = 1 << index;
        if (duty == null && !_saved[index].HasValue) return;
        byte flags = _read(main);
        if (duty.HasValue)
        {
            _saved[index] ??= (_read(mode), _read(speed), (flags & mask) != 0);
            _write(speed, duty.Value);
            _write(mode, (byte)(_saved[index].Value.Mode & 0x7f));
            if ((flags & mask) == 0) _write(main, (byte)(flags | mask));
            if (_read(speed) != duty || (_read(mode) & 0x80) != 0 || (_read(main) & mask) == 0)
                throw new IOException($"IT8772E PWM #{index + 1}: readback mismatch");
        }
        else
        {
            var original = _saved[index].Value;
            _write(speed, original.Duty);
            _write(mode, original.Mode);
            if (original.Enabled != ((flags & mask) != 0)) _write(main, (byte)(flags ^ mask));
            _saved[index] = null;
        }
    }
}
