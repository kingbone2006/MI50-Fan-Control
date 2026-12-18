using System.Reflection;
using LibreHardwareMonitor.Hardware;
using MI50FanControl.Hardware;
using MI50FanControl.Models;

if (HardwareNames.Board("Maker", "Model 1") != "Maker Model 1" ||
    HardwareNames.Board("Maker", "Maker Model 2") != "Maker Model 2" ||
    HardwareNames.Board("Maker", "To Be Filled By O.E.M.") != "" ||
    HardwareNames.JoinNames(["Unknown", "Chip A", "Chip B", "Chip A"]) != "Chip A, Chip B" ||
    HardwareNames.Adapter(" GPU model ", null) != "GPU model" ||
    HardwareNames.Adapter(null, null) != "" || new AmdGpuTelemetryData().GpuName != "")
    throw new Exception("Hardware label mismatch");
Console.WriteLine("PASS: hardware names and unknown model handling; system board: " + HardwareNames.ReadBoard());

var profile = Directory.CreateTempSubdirectory("MI50-support-test-");
try
{
    bool Open(bool visible, bool wasVisible) => MI50FanControl.Services.SupportPrompt.OnOpen(profile.FullName, visible, wasVisible);
    if (Open(false, false) || Open(true, false) || Open(true, true) || Open(false, true) ||
        !Open(true, false) || Open(true, false) || Open(true, false))
        throw new Exception("Support prompt must appear on second visible open only");
    Console.WriteLine("PASS: background, first launch, duplicate, tray hide, second open, subsequent launches");
}
finally { profile.Delete(true); }

// Simulate three X99 channels, with tach signals on #2 and #3 only.
var settings = new MI50FanControl.Services.SettingsService();
var engine = new MI50FanControl.Services.FanControlEngine(settings);
var loc = MI50FanControl.Services.LocalizationService.Instance;
var dashboard = new MI50FanControl.ViewModels.DashboardViewModel(settings, engine, loc);
var channels = (List<HardwareFanItem>)engine.SuperIo.ActiveFans;
for (int i = 0; i < 3; i++) channels.Add(new() { Id = $"Fan{i+1}", Identifier = $"PawnIO:control/{i}", Index = i });
var managerVm = new MI50FanControl.ViewModels.FanManagerViewModel(settings, engine.SuperIo, loc);
void Tick(long ms, float? gpuRpm, float? pwm = 46)
{
    channels[0].Activity.Sample(0, true, null, ms);
    channels[1].Activity.Sample(2328, true, null, ms);
    channels[2].Activity.Sample(gpuRpm, true, pwm, ms);
    dashboard.UpdateLiveTelemetry(new(new AmdGpuTelemetryData(), channels, 0, false, false, 0));
    managerVm.UpdateHardwareState(channels);
}
Tick(0, 1555); Tick(800,1555); Tick(5000,1555);
if (dashboard.RunningCount != 2 || !dashboard.ActiveFans.Select(f => f.Index).SequenceEqual(new[]{1,2}) || managerVm.VisibleFans.Count != 2 || channels[0].State != FanState.Unconfirmed) throw new Exception("Phantom fan");
managerVm.ShowAll = true;
if (managerVm.VisibleFans.Count != 3 || managerVm.VisibleFans[0].Index != 0) throw new Exception("Hidden channel");
managerVm.ShowAll = false;
settings.Current.FanConfigs = [Config("control/0")];
Tick(6000, 1555);
if (dashboard.ActiveFans.Count != 3 || dashboard.RunningCount != 2) throw new Exception("Hidden target");
settings.Current.FanConfigs = [Config("control/2")];
Tick(7000, 0); Tick(11999,0);
if (dashboard.RunningCount != 1 || dashboard.ActiveFans.Count != 2 || dashboard.HasStall || channels[2].State != FanState.Stopped) throw new Exception("Stopped / grace period");
Tick(12000, null);
if (!dashboard.HasStall || dashboard.ActiveFans[1].LiveRpm != null) throw new Exception("Missing stall warning");
Tick(12500,1555);
if (dashboard.HasStall || dashboard.RunningCount != 2) throw new Exception("Recovery");
Tick(13000,0,0); Tick(19000,0,0);
if (dashboard.HasStall) throw new Exception("Intentional zero PWM");
var late = new FanActivity();
late.Sample(null,false,null,0); late.Sample(null,false,null,5100);
if (late.State != FanState.NoSensor || late.Rpm != null) throw new Exception("No sensor");
late.Sample(float.PositiveInfinity,true,null,5200); late.Sample(1500,true,null,5500);
if (late.Confirmed) throw new Exception("Single spike");
late.Sample(1510,true,null,6000); late.Sample(null,true,null,7000);
if (!late.Confirmed || late.State != FanState.SignalLost) throw new Exception("Late tach");
Console.WriteLine("PASS: X99 3 PWM / 2 spinning, IDs, visibility, selected target, zero RPM, no signal, stall and recovery");

// No Computer.Open, no driver or physical writes.
using var manager = new SuperIoHardwareManager();
var fans = (List<HardwareFanItem>)manager.ActiveFans;
var writes = new List<string>();
void Add(string id, bool cpu = false)
{
    var control = DispatchProxy.Create<IControl, Stub>();
    ((Stub)(object)control).Call = (method, args) => { writes.Add(id + ":" + method + args.FirstOrDefault()); return null; };
    var sensor = DispatchProxy.Create<ISensor, Stub>();
    ((Stub)(object)sensor).Call = (_, _) => control;
    fans.Add(new HardwareFanItem { Identifier = "PawnIO:" + id, IsCpuFan = cpu, HasControl = true, LhmControlSensor = sensor });
}
Add("cpu", true); Add("case"); Add("gpu");
FanConfig Config(string id) => new() { FanIdentifier = "PawnIO:" + id, Mode = FanControlMode.FollowCurve };
var gpu = Config("gpu");
int count = 0;
void Check(string expected, params FanConfig[] configs)
{
    manager.Apply(configs, 42, false, false);
    Expect(expected);
}
void Expect(string expected)
{
    string actual = string.Join(",", writes);
    if (actual != expected) throw new Exception($"Expected [{expected}], got [{actual}]");
    writes.Clear(); count++;
}
Check(""); Check("", new FanConfig()); Check("", Config("cpu")); Check("", Config("missing"));
Check("", gpu, Config("case")); Check("", new FanConfig { FanIdentifier = "Fan_1", Mode = FanControlMode.FollowCurve });
Check("gpu:SetSoftware42", gpu);
fans.Reverse(); gpu.Mode = FanControlMode.FixedManual; gpu.FixedSpeedPercent = 67;
Check("gpu:SetSoftware67", gpu);
manager.Apply([gpu], 55, false, true); Expect("gpu:SetSoftware55");
gpu.MaxSafePwmPercent = 60; Check("gpu:SetSoftware60", gpu);
manager.Apply([gpu], 22, true, false); Expect("gpu:SetSoftware100");
Check("gpu:SetDefault,case:SetSoftware42", Config("case"));
gpu.Mode = FanControlMode.BiosDefault; Check("case:SetDefault", gpu);
manager.Apply([gpu], 100, true, false); Expect("");
fans[0].HasControl = false; Check("", Config("gpu"));
Add("gpu"); Check("", Config("gpu"));
Check("case:SetSoftware42", Config("case"));
manager.Dispose(); Expect("case:SetDefault");
Console.WriteLine($"PASS: {count} fan isolation checks");

// IT8772E: simulate the X99 register map with two unrelated channels active.
foreach (int channel in new[] { 0, 1, 2 })
{
    byte[] registers = new byte[256];
    int mask = 1 << channel;
    registers[0x13] = (byte)(0xf7 & ~mask);
    int mode = 0x15 + channel, duty = 0x63 + channel * 8;
    registers[mode] = 0x82;
    registers[duty] = 132;
    var initial = registers.ToArray();
    var chip = new LibreHardwareMonitor.Hardware.Motherboard.Lpc.IT8772Pwm(r => registers[r], (r,v) =>
    {
        if (r != mode && r != duty && r != 0x13) throw new Exception("Other header changed");
        registers[r] = v;
    });
    chip.Apply(channel, 64);
    chip.Apply(channel, 255);
    if (registers[mode] != 2 || registers[duty] != 255 || registers[0x13] != 0xf7) throw new Exception("PWM mismatch");
    registers[0x13] ^= 0x10;
    initial[0x13] ^= 0x10;
    chip.Apply(channel, null);
    if (!initial.SequenceEqual(registers)) throw new Exception("BIOS restore mismatch");
}
var blocked = new LibreHardwareMonitor.Hardware.Motherboard.Lpc.IT8772Pwm(_ => 0, (_,_) => {});
try { blocked.Apply(1, 255); throw new Exception("Ignored write not detected"); }
catch (IOException) { }
Console.WriteLine("PASS: IT8772E PWM 1/2/3, isolation, restore, rejected write");

public class Stub : DispatchProxy
{
    public Func<string, object?[], object?> Call = null!;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Call(method!.Name, args ?? []);
}
