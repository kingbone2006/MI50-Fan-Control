using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace MI50FanControl.Services
{
    public class UpdateInfo
    {
        public bool HasUpdate { get; set; }
        public string LatestVersion { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Changelog { get; set; } = string.Empty;
        public string DownloadUrl { get; set; } = string.Empty;
        public string Digest { get; set; } = string.Empty;
        public long Size { get; set; }
        public string ReleaseUrl { get; set; } = string.Empty;
    }

    public class UpdateService
    {
        public static readonly Version CurrentVersion = new Version(4, 0, 7);
        public static readonly string CurrentVersionDisplay = "v4.0.7";
        public const string GitHubApiUrl = "https://api.github.com/repos/kingbone2006/MI50-Fan-Control/releases/latest";
        public const string GitHubRepoUrl = "https://github.com/kingbone2006/MI50-Fan-Control";

        private readonly HttpClient _http;

        public UpdateService()
        {
            _http = new HttpClient();
            _http.DefaultRequestHeaders.Add("User-Agent", "MI50FanControl-App");
            _http.Timeout = TimeSpan.FromSeconds(10);
        }

        public async Task<UpdateInfo> CheckForUpdatesAsync()
        {
            try
            {
                var response = await _http.GetStringAsync(GitHubApiUrl);
                using var doc = JsonDocument.Parse(response);
                var root = doc.RootElement;

                string tagName = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
                string name = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? "" : "";
                string body = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() ?? "" : "";
                string htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() ?? "" : "";

                if (!Version.TryParse(tagName.TrimStart('v', 'V'), out var version) || version <= CurrentVersion)
                    return new UpdateInfo { LatestVersion = tagName, ReleaseUrl = htmlUrl };

                var info = new UpdateInfo { HasUpdate = true, LatestVersion = tagName, Title = name,
                    Changelog = body, ReleaseUrl = htmlUrl };
                if (root.TryGetProperty("assets", out var assets))
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        if (asset.GetProperty("name").GetString() != "MI50FanControl_Setup.exe") continue;
                        info.DownloadUrl = asset.GetProperty("browser_download_url").GetString() ?? "";
                        info.Digest = asset.TryGetProperty("digest", out var hash) ? hash.GetString() ?? "" : "";
                        info.Size = asset.TryGetProperty("size", out var size) ? size.GetInt64() : 0;
                        break;
                    }
                }
                return info;
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug("UpdateService", $"Check updates error: {ex.Message}");
                return new UpdateInfo { HasUpdate = false };
            }
        }

        internal static bool IsVerified(Stream file, UpdateInfo info)
        {
            if (info.Size <= 0 || file.Length != info.Size) return false;
            file.Position = 0;
            string digest = "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file));
            return digest.Equals(info.Digest, StringComparison.OrdinalIgnoreCase);
        }

        public async Task<string?> DownloadInstallerAsync(UpdateInfo info, IProgress<int>? progress = null)
        {
            if (!Version.TryParse(info.LatestVersion.TrimStart('v'), out var version) || version <= CurrentVersion ||
                info.DownloadUrl != $"{GitHubRepoUrl}/releases/download/{info.LatestVersion}/MI50FanControl_Setup.exe" ||
                info.Digest.Length != 71 || info.Size <= 0) return null;
            string tempFile = Path.Combine(Path.GetTempPath(), $"MI50FanControl_Setup_{Guid.NewGuid():N}.exe");
            try
            {
                using var res = await _http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
                res.EnsureSuccessStatusCode();
                using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(15));
                using var stream = await res.Content.ReadAsStreamAsync(timeout.Token);
                using var output = new FileStream(tempFile, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true);
                var buffer = new byte[81920];
                int n;
                while ((n = await stream.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    if (output.Position + n > info.Size) throw new InvalidDataException("Unexpected installer size");
                    await output.WriteAsync(buffer.AsMemory(0,n), timeout.Token);
                    progress?.Report((int)(100 * output.Position / info.Size));
                }
                if (!IsVerified(output, info)) throw new InvalidDataException("Setup SHA-256 or length mismatch");
                return tempFile;
            }
            catch (Exception ex)
            {
                try { File.Delete(tempFile); } catch { }
                LogService.Instance.Error("UpdateService", ex.Message);
                return null;
            }
        }
    }
}
