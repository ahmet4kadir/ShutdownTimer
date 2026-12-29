namespace ShutdownTimer.Core
{
    /// <summary>Time arithmetic, kept free of UI so that it can be tested.</summary>
    internal static class Schedule
    {
        public const int MaxHours = 240;

        public static int TotalSeconds(int hours, int minutes, int seconds) => hours * 3600 + minutes * 60 + seconds;

        /// <summary>The next moment the local clock shows the given time: today, or tomorrow if it has passed.</summary>
        public static DateTimeOffset NextOccurrence(DateTimeOffset now, int hour, int minute, TimeZoneInfo? zone = null)
        {
            zone ??= TimeZoneInfo.Local;
            DateTime today = TimeZoneInfo.ConvertTime(now, zone).Date;
            DateTimeOffset target = At(today);
            return target > now ? target : At(today.AddDays(1));

            DateTimeOffset At(DateTime day)
            {
                DateTime local = day.AddHours(hour).AddMinutes(minute);
                // A time skipped by the switch to summer time does not exist: use the hour after it.
                if (zone.IsInvalidTime(local)) local = local.AddHours(1);
                return new DateTimeOffset(local, zone.GetUtcOffset(local));
            }
        }

        public static int SecondsUntil(DateTimeOffset now, DateTimeOffset target) =>
            Math.Max(0, (int)Math.Ceiling((target - now).TotalSeconds));

        public static string FormatCountdown(int seconds) =>
            $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
    }
}
