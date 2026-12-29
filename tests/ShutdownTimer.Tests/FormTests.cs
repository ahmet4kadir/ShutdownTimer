using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using ShutdownTimer.Core;
using ShutdownTimer.UI;

namespace ShutdownTimer.Tests;

/// <summary>Stands in for Windows; no test in this project starts shutdown.exe.</summary>
internal sealed class FakeShutdownService : IShutdownService
{
    public List<string> Calls { get; } = [];
    public Queue<ShutdownResult> Results { get; } = new();

    public ShutdownResult Schedule(int seconds) => Record($"schedule {seconds}");
    public ShutdownResult Cancel() => Record("cancel");

    private ShutdownResult Record(string call)
    {
        Calls.Add(call);
        return Results.TryDequeue(out ShutdownResult result) ? result : new(ShutdownStatus.Success);
    }
}

public sealed class FormTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly FakeShutdownService _windows = new();
    private DateTimeOffset _now = DateTimeOffset.Now;

    private SettingsStore Store => new(Path.Combine(_folder, "settings.json"));

    private static readonly Localizer Turkish = Texts("tr");

    [Fact]
    public void SchedulesThenCountsDownThenCancels() => WithForm(new() { Language = "tr", Minutes = 30 }, form =>
    {
        Click(form, "Kapatmayı kur");
        Assert.Equal(["schedule 1800"], _windows.Calls);
        Assert.Equal("00:30:00", Find<CountdownRing>(form).Single().Text);
        Assert.NotNull(Store.Load().ScheduledFor);

        Click(form, "Kapatmayı iptal et");
        Assert.Equal(["schedule 1800", "cancel"], _windows.Calls);
        Assert.Empty(Find<CountdownRing>(form));
        Assert.Contains(Find<Label>(form), label => label.Text == Turkish["status.cancelled"]);
        Assert.Null(Store.Load().ScheduledFor);
    });

    [Fact]
    public void TotalHasNoExtraSecondWhileTheClockRuns() => WithForm(new() { Language = "tr", Minutes = 45 }, form =>
        Assert.Contains(Find<Label>(form), label => label.Text == "45 dk"), () => _now = _now.AddMilliseconds(3));

    [Fact]
    public void ZeroCannotBeScheduled() => WithForm(new() { Language = "tr", Minutes = 0 }, form =>
    {
        AppButton schedule = Button(form, "Kapatmayı kur");
        Assert.False(schedule.Enabled);
        Assert.Contains(Find<Label>(form), label => label.Text == Turkish["status.zero"]);
        Click(form, "15 dk");
        Assert.True(schedule.Enabled);
        Assert.Empty(_windows.Calls);
    });

    [Fact]
    public void PresetsAndTypingUpdateTheTotalAtOnce() => WithForm(new() { Language = "tr" }, form =>
    {
        Click(form, "2 sa");
        Assert.Contains(Find<Label>(form), label => label.Text == "2 sa");
        NumberBox[] boxes = [.. Find<NumberBox>(form)];
        Input(form, "Dakika").Text = "75";
        Assert.Equal("59", Input(form, "Dakika").Text);
        Input(form, "Saniye").Text = "60";
        Assert.Equal("59", Input(form, "Saniye").Text);
        Assert.Contains(Find<Label>(form), label => label.Text == "2 sa 59 dk 59 sn");
        Input(form, "Dakika").Text = "a-5";
        Assert.Contains(Find<Label>(form), label => label.Text == "2 sa 59 sn");
        Assert.Equal(3, boxes.Length);
    });

    [Fact]
    public void ClockModeSchedulesForThatTime()
    {
        _now = new DateTimeOffset(new DateTime(2026, 5, 10, 22, 30, 0, DateTimeKind.Local));
        WithForm(new() { Language = "tr", ClockHour = 23, ClockMinute = 15 }, form =>
        {
            Click(form, "Belirli saatte");
            Assert.Contains(Find<Label>(form), label => label.Text == "23:15 (bugün)");
            Click(form, "Kapatmayı kur");
            Assert.Equal(["schedule 2700"], _windows.Calls);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExistingShutdownIsReplacedOnlyWhenConfirmed(bool confirm) => WithForm(new() { Language = "tr", Minutes = 10 }, form =>
    {
        form.ConfirmReplace = () => confirm;
        _windows.Results.Enqueue(new(ShutdownStatus.AlreadyScheduled, 1190));
        Click(form, "Kapatmayı kur");
        Assert.Equal(confirm ? ["schedule 600", "cancel", "schedule 600"] : ["schedule 600"], _windows.Calls);
        Assert.Equal(confirm ? 1 : 0, Find<CountdownRing>(form).Count());
    });

    [Fact]
    public void CancellingNothingSaysSo() => WithForm(new() { Language = "tr" }, form =>
    {
        _windows.Results.Enqueue(new(ShutdownStatus.NothingScheduled, 1116));
        Click(form, "Kurulu kapatmayı iptal et");
        Assert.Contains(Find<Label>(form), label => label.Text == Turkish["status.nothingScheduled"]);
    });

    [Fact]
    public void FailedCancelKeepsTheCountdown() => WithForm(new() { Language = "tr" }, form =>
    {
        Click(form, "Kapatmayı kur");
        _windows.Results.Enqueue(new(ShutdownStatus.Failed, 5));
        Click(form, "Kapatmayı iptal et");
        Assert.Single(Find<CountdownRing>(form));
        Assert.Contains(Find<Label>(form), label => label.Text.Contains("hata 5"));
    });

    [Fact]
    public void PendingShutdownComesBackAndOldOneDoesNot()
    {
        WithForm(new() { ScheduledAt = _now, ScheduledFor = _now.AddHours(1) }, form => Assert.Single(Find<CountdownRing>(form)));
        WithForm(new() { ScheduledAt = _now.AddHours(-2), ScheduledFor = _now.AddHours(-1) }, form => Assert.Empty(Find<CountdownRing>(form)));
        // Set before the last restart of the computer.
        WithForm(new() { ScheduledAt = _now.AddYears(-1), ScheduledFor = _now.AddHours(1) }, form => Assert.Empty(Find<CountdownRing>(form)));
    }

    [Fact]
    public void LanguageChangesWithoutRestartAndIsSaved() => WithForm(new() { Language = "tr" }, form =>
    {
        Click(form, "Türkçe");
        ToolStripDropDown menu = form.LanguageMenu;
        Assert.True(menu.Visible);
        menu.Items.Cast<ToolStripItem>().Single(item => item.Text == "Deutsch").PerformClick();
        menu.Close();
        Assert.Equal(Localizer.Table("de")["app.title"], form.Text);
        Button(form, "Herunterfahren planen");
        Assert.Equal("de", Store.Load().Language);
    });

    public static TheoryData<string> AllLanguages => [.. Localizer.Languages];

    /// <summary>Goes through every screen and every message and measures that each text fits into its place.</summary>
    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void NoTextIsCutOff(string language)
    {
        Localizer texts = Texts(language);
        var longest = new AppSettings { Language = language, Hours = 240, Minutes = 59, Seconds = 59, ClockHour = 23, ClockMinute = 59 };
        WithForm(longest, form =>
        {
            AssertFits(form);
            Click(form, texts["mode.clock"]);
            AssertFits(form);
            _windows.Results.Enqueue(new(ShutdownStatus.NothingScheduled, 1116));
            Click(form, texts["action.cancelExisting"]);
            AssertFits(form);
            _windows.Results.Enqueue(new(ShutdownStatus.Failed, 5));
            Click(form, texts["action.cancelExisting"]);
            AssertFits(form);
            Click(form, texts["mode.duration"]);
            Click(form, texts["action.schedule"]);
            AssertFits(form);
        });
        longest.Hours = longest.Minutes = longest.Seconds = 0;
        WithForm(longest, AssertFits);
    }

    private static void AssertFits(Form1 form)
    {
        foreach (CountdownRing ring in Find<CountdownRing>(form))
        {
            int needed = TextRenderer.MeasureText(ring.Text, ring.Font, System.Drawing.Size.Empty, TextFormatFlags.NoPadding).Width;
            Assert.True(needed <= ring.InnerWidth, $"\"{ring.Text}\" needs {needed}, has {ring.InnerWidth}");
        }
        foreach (Label label in Find<Label>(form))
        {
            System.Drawing.Size needed = TextRenderer.MeasureText(label.Text, label.Font, new(label.Width, int.MaxValue), TextFormatFlags.WordBreak);
            Assert.True(needed.Width <= label.Width && needed.Height <= label.Height, $"\"{label.Text}\" needs {needed}, has {label.Size}");
        }
        foreach (AppButton button in Find<AppButton>(form))
        {
            Assert.True(button.ContentWidth() + 12 <= button.Width, $"\"{button.Text}\" needs {button.ContentWidth() + 12}, has {button.Width}");
        }
    }

    private void WithForm(AppSettings settings, Action<Form1> test, Func<DateTimeOffset>? clock = null)
    {
        Assert.True(Store.Save(settings));
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new Form1(_windows, Store, clock ?? (() => _now));
                form.Show();
                Application.DoEvents();
                test(form);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
    }

    private static Localizer Texts(string language)
    {
        var texts = new Localizer();
        texts.Use(language);
        return texts;
    }

    /// <summary>The controls of one kind that can be seen.</summary>
    private static IEnumerable<T> Find<T>(Control parent) where T : Control =>
        parent.Controls.Cast<Control>().Where(c => c.Visible).SelectMany(c => (c is T match ? [match] : Array.Empty<T>()).Concat(Find<T>(c)));

    private static AppButton Button(Control form, string text) => Find<AppButton>(form).Single(b => b.Text == text);

    private static TextBox Input(Control form, string name) => Find<TextBox>(form).Single(b => b.AccessibleName == name);

    private static void Click(Control form, string text)
    {
        Button(form, text).PerformClick();
        Application.DoEvents();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
