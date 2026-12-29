using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using ShutdownTimer.Core;

namespace ShutdownTimer.Tests;

public class ShutdownServiceTests
{
    [Theory]
    [InlineData(0, "Success")]
    [InlineData(1116, "NothingScheduled")]
    [InlineData(1190, "AlreadyScheduled")]
    [InlineData(5, "Failed")]
    public void ExitCodeDecidesTheResult(int code, string expected)
    {
        var service = new WindowsShutdownService(_ => code);
        Assert.Equal((expected, code), (service.Cancel().Status.ToString(), service.Cancel().ExitCode));
        Assert.Equal(expected, service.Schedule(60).Status.ToString());
    }

    [Fact]
    public void PassesTheRightArguments()
    {
        var calls = new List<string>();
        var service = new WindowsShutdownService(args => { calls.Add(string.Join(' ', args)); return 0; });
        service.Schedule(5400);
        service.Cancel();
        Assert.Equal(["/s /t 5400", "/a"], calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NeverRunsForZeroOrLess(int seconds)
    {
        var service = new WindowsShutdownService(_ => throw new InvalidOperationException("must not run"));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.Schedule(seconds));
    }

    [Fact]
    public void FailureToStartIsReported()
    {
        var service = new WindowsShutdownService(_ => throw new Win32Exception(2));
        Assert.Equal(new ShutdownResult(ShutdownStatus.Failed, 2), service.Cancel());
    }
}

public class ScheduleTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 10, 22, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(23, 0, 30 * 60)]
    [InlineData(22, 30, 24 * 3600)]
    [InlineData(7, 15, 8 * 3600 + 45 * 60)]
    public void ClockTimeIsTodayOrTomorrow(int hour, int minute, int expected) =>
        Assert.Equal(expected, Schedule.SecondsUntil(Now, Schedule.NextOccurrence(Now, hour, minute, TimeZoneInfo.Utc)));

    [Fact]
    public void SummerTimeSwitchIsCounted()
    {
        TimeZoneInfo berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var evening = new DateTimeOffset(2026, 3, 28, 23, 0, 0, TimeSpan.FromHours(1));
        Assert.Equal(7 * 3600, Schedule.SecondsUntil(evening, Schedule.NextOccurrence(evening, 7, 0, berlin)));
        Assert.Equal(3, Schedule.NextOccurrence(evening, 2, 30, berlin).Hour);
    }

    [Theory]
    [InlineData(0, "00:00:00")]
    [InlineData(5400, "01:30:00")]
    [InlineData(240 * 3600 + 59 * 60 + 59, "240:59:59")]
    public void CountdownFormat(int seconds, string expected) => Assert.Equal(expected, Schedule.FormatCountdown(seconds));
}

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private SettingsStore Store => new(Path.Combine(_folder, "ShutdownTimer", "settings.json"));

    [Fact]
    public void DefaultPathIsInAppData() => Assert.Equal(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShutdownTimer", "settings.json"),
        SettingsStore.Default().FilePath);

    [Fact]
    public void SavedValuesComeBack()
    {
        Assert.True(Store.Save(new AppSettings { Language = "de", Theme = ThemeMode.Dark, Hours = 3, Minutes = 4, Seconds = 5 }));
        AppSettings loaded = Store.Load();
        Assert.Equal(("de", ThemeMode.Dark, 3, 4, 5), (loaded.Language, loaded.Theme, loaded.Hours, loaded.Minutes, loaded.Seconds));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"Hours\":\"many\"}")]
    [InlineData("{\"Theme\":\"Purple\"}")]
    public void DamagedFileGivesDefaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Store.FilePath)!);
        File.WriteAllText(Store.FilePath, content);
        AppSettings loaded = Store.Load();
        Assert.Equal((null, ThemeMode.System, 0, 30), (loaded.Language, loaded.Theme, loaded.Hours, loaded.Minutes));
    }

    [Fact]
    public void OutOfRangeValuesAreLimited()
    {
        Store.Save(new AppSettings { Theme = (ThemeMode)9, Hours = 9999, Minutes = 60, Seconds = -1, ClockHour = 24 });
        AppSettings loaded = Store.Load();
        Assert.Equal((ThemeMode.System, 240, 59, 0, 23), (loaded.Theme, loaded.Hours, loaded.Minutes, loaded.Seconds, loaded.ClockHour));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}

public class LocalizerTests
{
    [Fact]
    public void EveryLanguageHasEveryText()
    {
        IReadOnlyDictionary<string, string> english = Localizer.Table("en");
        foreach (string language in Localizer.Languages)
        {
            IReadOnlyDictionary<string, string> table = Localizer.Table(language);
            Assert.Equal(english.Keys.Order(), table.Keys.Order());
            foreach ((string key, string text) in table)
            {
                Assert.False(string.IsNullOrWhiteSpace(text), $"{language}: {key}");
                Assert.DoesNotContain('\uFFFD', text);
                Assert.Equal(Placeholders(english[key]), Placeholders(text));
            }
        }

        static IEnumerable<string> Placeholders(string text) => Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Order();
    }

    [Theory]
    [InlineData(null, "tr-TR", "tr")]
    [InlineData(null, "de-AT", "de")]
    [InlineData(null, "es-MX", "es")]
    [InlineData(null, "ja-JP", "en")]
    [InlineData("es", "tr-TR", "es")]
    [InlineData("xx", "tr-TR", "tr")]
    public void PicksLanguage(string? saved, string windows, string expected) =>
        Assert.Equal(expected, Localizer.Resolve(saved, CultureInfo.GetCultureInfo(windows)));

    [Theory]
    [InlineData(0, "0 sn")]
    [InlineData(3600, "1 sa")]
    [InlineData(5405, "1 sa 30 dk 5 sn")]
    public void DurationText(int seconds, string expected)
    {
        var texts = new Localizer();
        texts.Use("tr");
        Assert.Equal(expected, texts.Duration(seconds));
    }
}
