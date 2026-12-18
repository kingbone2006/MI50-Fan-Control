using System.IO;

namespace MI50FanControl.Services;

internal static class SupportPrompt
{
    internal const string CoffeeUrl = "https://ko-fi.com/kingbone2006";
    internal static string StateDirectory => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.ApplicationData), "MI50FanControl");

    // Separate from hardware settings so resetting fan profiles never repeats the invitation.
    internal static bool OnOpen(string directory, bool visible, bool wasVisible)
    {
        if (!visible || wasVisible) return false;
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "support-opens.txt");
            using var state = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            int previous = state.ReadByte();
            if (previous != -1 && previous != '1') return false;
            state.Position = 0;
            state.WriteByte(previous == -1 ? (byte)'1' : (byte)'2');
            return previous == '1';
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
