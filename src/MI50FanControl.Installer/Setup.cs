using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MI50FanControl.Installer;

internal static class Setup
{
    internal static bool English { get; set; }
    internal static bool SavedEnglish()
    {
        try
        {
            using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Data, "appsettings.json")));
            return json.RootElement.GetProperty("Language").GetString() == "en";
        }
        catch { return false; }
    }

    internal static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MI50FanControl");
    internal static readonly string App = Path.Combine(Root, "MI50FanControl.exe");
    private static readonly string Maintenance = Path.Combine(Root, "MI50Setup.exe");
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MI50FanControl";
    private static readonly string[] Files = ["Assets/app.ico", "lang/en.json", "lang/vi.json", "lang/template.json", "TEST-VI.txt", "Fork-LICENSE.txt", "LHM-Source.zip", "MI50FanControl.exe"];
    private static readonly string Menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MI50FanControl", "MI50 Fan Control.lnk");
    private static readonly string Desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MI50 Fan Control.lnk");

    internal static void WaitForUpdater(string[] args)
    {
        int index = Array.IndexOf(args, "--wait-pid");
        if (index < 0) return;
        if (index + 1 >= args.Length || !int.TryParse(args[index + 1], out int pid)) throw new ArgumentException("Invalid updater PID");
        Process process;
        try { process = Process.GetProcessById(pid); }
        catch (ArgumentException) { return; }
        using (process)
        {
            if (process.WaitForExit(15000)) return;
            if (!args.Contains("--clean-update") || process.SessionId != Process.GetCurrentProcess().SessionId ||
                !string.Equals(process.MainModule?.FileName, App, StringComparison.OrdinalIgnoreCase) ||
                System.Windows.MessageBox.Show(English ? "The app did not exit. Force stop? BIOS fan control may not be restored." : "Ứng dụng chưa thoát. Ép dừng có thể khiến quạt chưa được trả về BIOS. Tiếp tục?", "MI50 Fan Control", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning, System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes)
                throw new IOException("Exit MI50 Fan Control before installing.");
            process.Kill();
            if (!process.WaitForExit(5000)) throw new IOException("MI50 Fan Control is still running.");
        }
    }

    private static void CheckClosed()
    {
        if (Process.GetProcessesByName("MI50FanControl").Length > 0)
            throw new IOException(English ? "Exit MI50 Fan Control from the system tray first." : "Hãy thoát MI50 Fan Control từ khay hệ thống trước.");
        foreach (string dir in new[] { Root, Path.Combine(Root, "lang"), Path.Combine(Root, "Assets") })
            if (Directory.Exists(dir) && File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) throw new IOException(dir);
    }

    internal static void Extract(string dir)
    {
        foreach (string name in Files)
        {
            string file = Path.Combine(dir, name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var data = typeof(Setup).Assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
            using var output = File.Open(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            data.CopyTo(output);
        }
    }

    internal static PawnIoInstallResult Install(bool desktop)
    {
        CheckClosed();
        Directory.CreateDirectory(Root);
        string stage = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            Extract(stage);
            File.Copy(Environment.ProcessPath!, Path.Combine(stage, "MI50Setup.exe"));
            var status = PawnIoInstallerService.EnsureInstalled(stage);
            CheckClosed();
            foreach (var file in Files.Append("MI50Setup.exe"))
            {
                var target = Path.Combine(Root, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(Path.Combine(stage, file), target, true);
            }
            using var key = Registry.CurrentUser.CreateSubKey(Key);
            key.SetValue("InstallLanguage", English ? "en" : "vi");
            key.SetValue("DisplayName", "MI50 Fan Control");
            key.SetValue("DisplayVersion", "4.0.7");
            key.SetValue("InstallLocation", Root);
            key.SetValue("DisplayIcon", App);
            key.SetValue("UninstallString", $"\"{Maintenance}\" --uninstall");
            Shortcut(Menu);
            if (desktop) Shortcut(Desktop);
            return status;
        }
        finally { Directory.Delete(stage, true); }
    }

    private static void Shortcut(string link)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true)!)!;
        dynamic shortcut = shell.CreateShortcut(link);
        shortcut.TargetPath = App;
        shortcut.WorkingDirectory = Root;
        shortcut.Arguments = "";
        shortcut.IconLocation = App;
        shortcut.Save();
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string source, string? destination, int flags);

    private static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MI50FanControl");

    private static void CheckFolder(string path)
    {
        if (Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Linked directory: " + path);
    }

    private static void DeleteIfPresent(string path)
    {
        try { File.Delete(path); }
        catch (DirectoryNotFoundException) { }
    }

    private static void RemoveEmpty(string dir)
    {
        if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    internal static void RemoveFiles(string root, string data, bool purge)
    {
        foreach (var dir in new[] { root, Path.Combine(root,"Assets"), Path.Combine(root,"lang"), Path.Combine(root,"Engine") }) CheckFolder(dir);
        if (purge)
        {
            CheckFolder(data);
            string logs = Path.Combine(data, "Logs");
            CheckFolder(logs);
            if (Directory.Exists(logs))
            {
                DeleteIfPresent(Path.Combine(logs,"app.log"));
                foreach (var log in Directory.EnumerateFiles(logs, "mi50_debug_????????_??????.log"))
                    if (System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(log), @"^mi50_debug_\d{8}_\d{6}\.log$")) DeleteIfPresent(log);
                RemoveEmpty(logs);
            }
            DeleteIfPresent(Path.Combine(data,"support-opens.txt"));
            DeleteIfPresent(Path.Combine(data,"appsettings.json"));
            RemoveEmpty(data);
        }
        // Only remove known app files, never recursively delete user or shared folders.
        foreach (var file in Files.Concat(new[] { "Uninstall.exe", "Engine/driver_0.sys", "Engine/instspeedfan.exe", "Engine/sfextra.dll", "Engine/speedfan.exe", "Engine/speedfan.sys", "Engine/speedfanparams.cfg", "Engine/speedfansens.cfg" }))
            DeleteIfPresent(Path.Combine(root, file));
        foreach (string dir in new[] { "Assets", "lang", "Engine" }) RemoveEmpty(Path.Combine(root, dir));
    }

    internal static bool Uninstall(bool purge)
    {
        CheckClosed();
        CheckFolder(Path.GetDirectoryName(Menu)!);
        RemoveFiles(Root, Data, purge);
        DeleteIfPresent(Menu);
        DeleteIfPresent(Path.Combine(Path.GetDirectoryName(Menu)!, "Uninstall MI50 Fan Control.lnk"));
        RemoveEmpty(Path.GetDirectoryName(Menu)!);
        DeleteIfPresent(Desktop);
        MI50FanControl.Services.AutoStartService.SetAutoStart(false);
        if (MI50FanControl.Services.AutoStartService.IsAutoStartEnabled()) throw new IOException("Could not remove MI50FanControl startup entry.");
        bool reboot = false;
        if (File.Exists(Maintenance))
        {
            if (string.Equals(Environment.ProcessPath, Maintenance, StringComparison.OrdinalIgnoreCase))
            {
                // Do not schedule deletion of a future installation at the same path.
                var retired = Path.Combine(Root, $"{Guid.NewGuid():N}.old");
                File.Move(Maintenance, retired);
                if (!MoveFileEx(retired, null, 4)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                reboot = true;
                if (Directory.EnumerateFileSystemEntries(Root).Count() == 1) MoveFileEx(Root, null, 4);
            }
            else DeleteIfPresent(Maintenance);
        }
        Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        if (!reboot) RemoveEmpty(Root);
        return reboot;
    }
}
