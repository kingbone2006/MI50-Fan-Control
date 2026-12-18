using MI50FanControl.Models;

namespace MI50FanControl.Hardware;

internal readonly record struct FanTarget(HardwareFanItem Fan, float Percent)
{
    internal static FanTarget? Resolve(IReadOnlyList<FanConfig> configs, IReadOnlyList<HardwareFanItem> fans,
        float globalPwm, bool boost, bool manual)
    {
        FanConfig? selected = null;
        foreach (var cfg in configs)
        {
            if (cfg.Mode == FanControlMode.BiosDefault) continue;
            if (selected != null || cfg.IsCpuFan || cfg.Mode is not (FanControlMode.FixedManual or FanControlMode.FollowCurve))
                return null;
            selected = cfg;
        }
        if (selected?.FanIdentifier?.StartsWith("PawnIO:", StringComparison.Ordinal) != true) return null;

        HardwareFanItem? match = null;
        foreach (var fan in fans)
        {
            if (fan.Identifier != selected.FanIdentifier) continue;
            if (match != null || !fan.HasControl || fan.IsCpuFan) return null;
            match = fan;
        }
        if (match == null) return null;
        if (boost) return new(match, 100f);
        float low = selected.MinSafePwmPercent, high = selected.MaxSafePwmPercent;
        float requested = !manual && selected.Mode == FanControlMode.FixedManual ? selected.FixedSpeedPercent : globalPwm;
        if (!(low >= 0 && high <= 100 && low <= high) || !float.IsFinite(requested)) return null;
        return new(match, Math.Clamp(requested, low, high));
    }
}
