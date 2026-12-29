using System.Text.Json;
using System.Text.Json.Serialization;

namespace ShutdownTimer.Core
{
    internal enum ThemeMode { System, Light, Dark }

    internal enum TimerMode { Duration, Clock }

    internal sealed class AppSettings
    {
        /// <summary>Language code, or null to follow Windows.</summary>
        public string? Language { get; set; }
        public ThemeMode Theme { get; set; }
        public TimerMode Mode { get; set; }
        public int Hours { get; set; }
        public int Minutes { get; set; } = 30;
        public int Seconds { get; set; }
        public int ClockHour { get; set; } = 23;
        public int ClockMinute { get; set; }

        /// <summary>The pending shutdown, so that the countdown comes back when the app is reopened.</summary>
        public DateTimeOffset? ScheduledAt { get; set; }
        public DateTimeOffset? ScheduledFor { get; set; }

        internal AppSettings Normalize()
        {
            if (!Enum.IsDefined(Theme)) Theme = ThemeMode.System;
            if (!Enum.IsDefined(Mode)) Mode = TimerMode.Duration;
            Hours = Math.Clamp(Hours, 0, Schedule.MaxHours);
            Minutes = Math.Clamp(Minutes, 0, 59);
            Seconds = Math.Clamp(Seconds, 0, 59);
            ClockHour = Math.Clamp(ClockHour, 0, 23);
            ClockMinute = Math.Clamp(ClockMinute, 0, 59);
            return this;
        }
    }

    internal sealed class SettingsStore(string path)
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        public string FilePath => path;

        public static SettingsStore Default() => new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShutdownTimer", "settings.json"));

        /// <summary>Loads the settings; a missing or damaged file gives the defaults.</summary>
        public AppSettings Load()
        {
            try
            {
                return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? new()).Normalize();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return new AppSettings();
            }
        }

        /// <summary>Returns false if the file could not be written; the app keeps working without it.</summary>
        public bool Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
                File.Move(temporary, path, overwrite: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
