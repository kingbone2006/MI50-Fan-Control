using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace MI50FanControl.Services
{
    public class LanguageOption
    {
        public string Code { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }

    public class LocalizationService : INotifyPropertyChanged
    {
        private static LocalizationService? _instance;
        public static LocalizationService Instance => _instance ??= new LocalizationService();

        private volatile Dictionary<string, string> _currentStrings = new();
        private string _currentLanguage = "vi";

        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler? LanguageChanged;

        public string CurrentLanguage => _currentLanguage;

        public string this[string key]
        {
            get
            {
                if (_currentStrings.TryGetValue(key, out var val))
                {
                    return val;
                }
                return key;
            }
        }

        public string Get(string key, string fallback = "")
        {
            if (_currentStrings.TryGetValue(key, out var val))
            {
                return val;
            }
            return string.IsNullOrEmpty(fallback) ? key : fallback;
        }

        public List<LanguageOption> GetAvailableLanguages()
        {
            var list = new List<LanguageOption>
            {
                new LanguageOption { Code = "vi", DisplayName = "Tiếng Việt (Vietnamese)" },
                new LanguageOption { Code = "en", DisplayName = "English (Tiếng Anh)" }
            };

            string langDir = GetLangDirectory();
            if (Directory.Exists(langDir))
            {
                foreach (var file in Directory.GetFiles(langDir, "*.json"))
                {
                    string filename = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                    if (filename == "template" || filename == "vi" || filename == "en") continue;

                    list.Add(new LanguageOption
                    {
                        Code = filename,
                        DisplayName = filename.ToUpperInvariant()
                    });
                }
            }

            return list;
        }

        public void SetLanguage(string langCode)
        {
            _currentLanguage = string.IsNullOrWhiteSpace(langCode) ? "vi" : langCode.ToLowerInvariant();
            LoadLanguage(_currentLanguage);

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        private void LoadLanguage(string code)
        {
            // Publish a complete snapshot: logging may use translations on a worker thread.
            var strings = new Dictionary<string, string>();
            foreach (string language in new[] { "en", code }.Distinct())
            {
                if (!language.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')) continue;
                try
                {
                    var path = Path.Combine(GetLangDirectory(), language + ".json");
                    var values = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                    if (values != null)
                        foreach (var pair in values)
                            if (!string.IsNullOrWhiteSpace(pair.Value)) strings[pair.Key] = pair.Value;
                }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
            }
            _currentStrings = strings;
        }

        public static string T(string key, params object[] values) =>
            values.Length == 0 ? Instance[key] : Format(Instance[key], values);

        private static string Format(string text, object[] values)
        {
            try { return string.Format(text, values); }
            catch (FormatException) { return text; }
        }

        public string GetLangDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string localLang = Path.Combine(baseDir, "lang");
            if (Directory.Exists(localLang)) return localLang;

            // Fallback for development debugging
            string devLang = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\lang"));
            if (Directory.Exists(devLang)) return devLang;

            return localLang;
        }

        public void OpenLanguageFolder()
        {
            string dir = GetLangDirectory();
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true,
                    Verb = "open"
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LocalizationService] Open folder error: {ex.Message}");
            }
        }
    }
}
