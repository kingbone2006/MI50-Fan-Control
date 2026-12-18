using System.IO;
using System.Security.Cryptography;
using MI50FanControl.Installer;
using static MI50FanControl.Installer.PawnIoInstallerService;

internal class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (Compatible(null) || Compatible(new(1,9)) || !Compatible(new(2,0)) || !Compatible(new(2,2,0)) || !Compatible(new(3,0))) throw new Exception("Version check");
        var dir = Directory.CreateTempSubdirectory("MI50-test-");
        try
        {
            Setup.Extract(dir.FullName);
            string driver = Path.Combine(dir.FullName, "PawnIO_setup.exe");
            ExtractEmbeddedInstaller(driver);
            VerifyInstallerHash(driver);
            File.AppendAllText(driver,"bad");
            try { VerifyInstallerHash(driver); throw new Exception("Corrupt driver accepted"); }
            catch (InvalidDataException) { }
            using var app = File.OpenRead(Path.Combine(dir.FullName,"MI50FanControl.exe"));
            using var expected = File.OpenRead(args.Single());
            if (!SHA256.HashData(app).SequenceEqual(SHA256.HashData(expected))) throw new Exception("Wrong app");
            var root = Path.Combine(dir.FullName, "sandbox");
            var data = Path.Combine(dir.FullName, "profile");
            Directory.CreateDirectory(Path.Combine(data, "Logs"));
            var config = Path.Combine(data, "appsettings.json");
            var log = Path.Combine(data, "Logs", "app.log");
            var unrelated = Path.Combine(data, "Logs", "personal.txt");
            var marker = Path.Combine(data, "support-opens.txt");
            foreach (var f in new[] { config, log, unrelated, marker }) File.WriteAllText(f, "test");
            Setup.Extract(root);
            Setup.RemoveFiles(root, data, false);
            if (!File.Exists(config) || !File.Exists(log) || !File.Exists(marker) || Directory.EnumerateFileSystemEntries(root).Any()) throw new Exception("Normal uninstall");
            Setup.Extract(root);
            File.WriteAllText(Path.Combine(root, "other.txt"), "keep");
            Setup.RemoveFiles(root, data, true);
            if (File.Exists(config) || File.Exists(log) || File.Exists(marker) || !File.Exists(unrelated) || !File.Exists(Path.Combine(root,"other.txt"))) throw new Exception("Clean uninstall");
            File.Delete(unrelated);
            Setup.RemoveFiles(root, data, true);
            if (Directory.Exists(data)) throw new Exception("Empty data folder");
            Console.WriteLine("PASS: keep settings, purge, preserve unrelated files, repeated cleanup in sandbox");
            var window = new MainWindow();
            window.LangEnRadio.IsChecked = true;
            if (!Setup.English || window.HeaderTitleText.Text != "MI50 Fan Control Setup") throw new Exception("English setup");
            window.LangViRadio.IsChecked = true;
            if (Setup.English || !window.HeaderTitleText.Text.StartsWith("Cài")) throw new Exception("Vietnamese setup");
            window.Close();
            Console.WriteLine("PASS: installer English/Vietnamese switching");
            Console.WriteLine("PASS: WPF, version policy, payload extraction, app + driver hashes, corruption rejection");
        }
        finally { dir.Delete(true); }
    }
}
