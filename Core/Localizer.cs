using System.Globalization;
using System.Text.Json;

namespace ShutdownTimer.Core
{
    /// <summary>Texts of the interface, read from the embedded Languages/*.json files.</summary>
    internal sealed class Localizer
    {
        public const string Fallback = "en";

        /// <summary>Order of the language menu.</summary>
        public static readonly IReadOnlyList<string> Languages = ["tr", "en", "de", "es", "fr", "pt", "ru"];

        private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Tables =
            Languages.ToDictionary(code => code, Read);

        public string Language { get; private set; } = Fallback;

        public CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(Fallback);

        public string this[string key] => Tables[Language][key];

        public string Format(string key, params object[] args) => string.Format(Culture, this[key], args);

        public void Use(string? language)
        {
            Language = Resolve(language, CultureInfo.CurrentUICulture);
            Culture = CultureInfo.GetCultureInfo(Language);
        }

        /// <summary>The saved language if it is known, else the Windows language, else English.</summary>
        public static string Resolve(string? saved, CultureInfo windows)
        {
            if (saved is not null && Languages.Contains(saved)) return saved;
            string code = windows.TwoLetterISOLanguageName;
            return Languages.Contains(code) ? code : Fallback;
        }

        public static string NativeName(string language) => Tables[language]["language.name"];

        public static IReadOnlyDictionary<string, string> Table(string language) => Tables[language];

        /// <summary>For example "1 h 30 min"; parts that are zero are left out.</summary>
        public string Duration(int totalSeconds)
        {
            var parts = new List<string>();
            if (totalSeconds >= 3600) parts.Add($"{totalSeconds / 3600} {this["unit.hour"]}");
            if (totalSeconds / 60 % 60 > 0) parts.Add($"{totalSeconds / 60 % 60} {this["unit.minute"]}");
            if (totalSeconds % 60 > 0 || parts.Count == 0) parts.Add($"{totalSeconds % 60} {this["unit.second"]}");
            return string.Join(" ", parts);
        }

        /// <summary>For example "23:45 (tomorrow)".</summary>
        public string Moment(DateTimeOffset now, DateTimeOffset target)
        {
            DateTime day = target.LocalDateTime;
            string when = (day.Date - now.LocalDateTime.Date).Days switch
            {
                0 => this["day.today"],
                1 => this["day.tomorrow"],
                _ => day.ToString("d MMM", Culture),
            };
            return $"{day.ToString("HH:mm", CultureInfo.InvariantCulture)} ({when})";
        }

        private static IReadOnlyDictionary<string, string> Read(string language)
        {
            using Stream stream = typeof(Localizer).Assembly.GetManifestResourceStream($"lang.{language}.json")
                ?? throw new InvalidOperationException($"Language file missing: {language}");
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
        }
    }
}
