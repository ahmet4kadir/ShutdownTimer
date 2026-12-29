using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Win32;
using ShutdownTimer.Core;
using ShutdownTimer.UI;

namespace ShutdownTimer
{
    // Ekranın davranışı burada, yerleşimi Form1.Layout.cs dosyasındadır.
    [DesignerCategory("Code")]
    internal sealed partial class Form1 : Form
    {
        internal const string RepositoryUrl = "https://github.com/ahmet4kadir/ShutdownTimer";

        private enum StatusKind { Neutral, Success, Error }

        private readonly IShutdownService _shutdown;
        private readonly SettingsStore _store;
        private readonly Func<DateTimeOffset> _now;
        private readonly AppSettings _settings;
        private readonly Localizer _texts = new();
        private readonly System.Windows.Forms.Timer _clock = new() { Interval = 250 };

        // Metin değil, metni üreten işlev saklanır; böylece dil değişince mesaj da çevrilir.
        private Func<string>? _status;
        private StatusKind _statusKind;
        private bool _loaded;

        /// <summary>Asks whether an existing shutdown may be replaced. Tests answer without a dialog.</summary>
        internal Func<bool> ConfirmReplace { get; set; }

        public Form1(IShutdownService shutdown, SettingsStore store, Func<DateTimeOffset>? now = null)
        {
            _shutdown = shutdown;
            _store = store;
            _now = now ?? (() => DateTimeOffset.Now);
            _settings = store.Load();
            _texts.Use(_settings.Language);
            ConfirmReplace = AskToReplace;

            BuildLayout();
            LoadValues();
            ForgetFinishedShutdown();

            ApplyTheme();
            ApplyLanguage();
            _loaded = true;

            _clock.Tick += (_, _) => RefreshTime();
            _clock.Start();
            SystemEvents.UserPreferenceChanged += OnWindowsPreferenceChanged;
        }

        private bool IsScheduled => _settings.ScheduledFor is not null;

        private void LoadValues()
        {
            _hours.Value = _settings.Hours;
            _minutes.Value = _settings.Minutes;
            _seconds.Value = _settings.Seconds;
            _clockHour.Value = _settings.ClockHour;
            _clockMinute.Value = _settings.ClockMinute;
        }

        /// <summary>A saved shutdown counts only if it is still ahead and the computer has not restarted since.</summary>
        private void ForgetFinishedShutdown()
        {
            DateTimeOffset started = _now() - TimeSpan.FromMilliseconds(Environment.TickCount64);
            bool pending = _settings.ScheduledFor > _now() && _settings.ScheduledAt >= started;
            if (!pending) _settings.ScheduledAt = _settings.ScheduledFor = null;
        }

        private void ValuesChanged()
        {
            if (!_loaded) return;
            _settings.Hours = _hours.Value;
            _settings.Minutes = _minutes.Value;
            _settings.Seconds = _seconds.Value;
            _settings.ClockHour = _clockHour.Value;
            _settings.ClockMinute = _clockMinute.Value;
            SetStatus(null);
            RefreshTime();
        }

        private void SetDuration(int totalSeconds)
        {
            _hours.Value = totalSeconds / 3600;
            _minutes.Value = totalSeconds / 60 % 60;
            _seconds.Value = totalSeconds % 60;
        }

        private void SetMode(TimerMode mode)
        {
            _settings.Mode = mode;
            SetStatus(null);
            RefreshPages();
        }

        /// <summary>The moment the current input stands for, or null if no time has been entered.</summary>
        private DateTimeOffset? Target(DateTimeOffset now)
        {
            if (_settings.Mode == TimerMode.Clock) return Schedule.NextOccurrence(now, _clockHour.Value, _clockMinute.Value);
            int total = Schedule.TotalSeconds(_hours.Value, _minutes.Value, _seconds.Value);
            return total > 0 ? now.AddSeconds(total) : null;
        }

        private void ScheduleShutdown()
        {
            if (Target(_now()) is null) return;

            ShutdownResult result = ScheduleTarget(out DateTimeOffset target);
            if (result.Status == ShutdownStatus.AlreadyScheduled)
            {
                if (!ConfirmReplace()) return;
                ShutdownResult cancelled = _shutdown.Cancel();
                if (cancelled.Status is not (ShutdownStatus.Success or ShutdownStatus.NothingScheduled))
                {
                    ShowFailure(cancelled);
                    return;
                }
                result = ScheduleTarget(out target);
            }

            if (result.Status != ShutdownStatus.Success)
            {
                ShowFailure(result);
                return;
            }

            _settings.ScheduledAt = _now();
            _settings.ScheduledFor = target;
            SetStatus(() => _texts["status.scheduled"], StatusKind.Success);
            SaveSettings();
            RefreshPages();
            _cancel.Focus();
        }

        private ShutdownResult ScheduleTarget(out DateTimeOffset target)
        {
            // Computed anew for each attempt, because the question about replacing can stay open for a while.
            DateTimeOffset now = _now();
            target = Target(now)!.Value;
            return _shutdown.Schedule(Schedule.SecondsUntil(now, target));
        }

        private void CancelShutdown()
        {
            ShutdownResult result = _shutdown.Cancel();
            switch (result.Status)
            {
                case ShutdownStatus.Success:
                    SetStatus(() => _texts["status.cancelled"], StatusKind.Success);
                    break;
                case ShutdownStatus.NothingScheduled:
                    SetStatus(() => _texts["status.nothingScheduled"]);
                    break;
                default:
                    ShowFailure(result);
                    return;
            }
            LeaveCountdown();
        }

        private void LeaveCountdown()
        {
            _settings.ScheduledAt = _settings.ScheduledFor = null;
            SaveSettings();
            RefreshPages();
        }

        private void ShowFailure(ShutdownResult result) => SetStatus(
            () => _texts.Format("status.failed", result.ExitCode, new Win32Exception(result.ExitCode).Message), StatusKind.Error);

        private bool AskToReplace()
        {
            var replace = new TaskDialogButton(_texts["replace.confirm"]);
            var keep = new TaskDialogButton(_texts["replace.keep"]);
            var page = new TaskDialogPage
            {
                Caption = _texts["app.title"],
                Heading = _texts["replace.heading"],
                Text = _texts["replace.text"],
                Icon = TaskDialogIcon.Warning,
                AllowCancel = true,
                Buttons = { replace, keep },
                DefaultButton = keep,
            };
            return TaskDialog.ShowDialog(this, page) == replace;
        }

        private void SetLanguage(string language)
        {
            _settings.Language = language;
            _texts.Use(language);
            SaveSettings();
            ApplyLanguage();
        }

        private void SetTheme(ThemeMode theme)
        {
            _settings.Theme = theme;
            SaveSettings();
            ApplyTheme();
        }

        private void OnWindowsPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General && _settings.Theme == ThemeMode.System && IsHandleCreated) BeginInvoke(ApplyTheme);
        }

        private void OpenRepository()
        {
            try
            {
                Process.Start(new ProcessStartInfo(RepositoryUrl) { UseShellExecute = true })?.Dispose();
            }
            catch (Win32Exception)
            {
                SetStatus(() => _texts["status.linkFailed"], StatusKind.Error);
            }
        }

        private void SaveSettings()
        {
            if (!_store.Save(_settings)) SetStatus(() => _texts["status.settingsNotSaved"], StatusKind.Error);
        }

        private void SetStatus(Func<string>? text, StatusKind kind = StatusKind.Neutral)
        {
            _status = text;
            _statusKind = kind;
            RefreshStatus();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!IsScheduled) (_settings.Mode == TimerMode.Duration ? _hours : _clockHour).Input.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel) _store.Save(_settings);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.UserPreferenceChanged -= OnWindowsPreferenceChanged;
                _clock.Dispose();
                _languageMenu.Dispose();
                _themeMenu.Dispose();
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
