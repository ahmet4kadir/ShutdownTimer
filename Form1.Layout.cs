using ShutdownTimer.Core;
using ShutdownTimer.UI;

namespace ShutdownTimer
{
    // Bütün ölçüler %100 ölçek (96 DPI) içindir; Windows ölçeğine göre form kendisi büyütür.
    internal sealed partial class Form1
    {
        private static readonly int[] PresetSeconds = [15 * 60, 30 * 60, 3600, 2 * 3600];

        private readonly NumberBox _hours = new(Schedule.MaxHours);
        private readonly NumberBox _minutes = new(59);
        private readonly NumberBox _seconds = new(59);
        private readonly NumberBox _clockHour = new(23);
        private readonly NumberBox _clockMinute = new(59);

        private readonly AppButton _languageButton = new(ButtonKind.Ghost) { Icon = "\uE774" };
        private readonly AppButton _themeButton = new(ButtonKind.Ghost) { Icon = "\uE706" };
        private readonly AppButton _durationTab = new(ButtonKind.Outline);
        private readonly AppButton _clockTab = new(ButtonKind.Outline);
        private readonly AppButton[] _presets = [.. PresetSeconds.Select(_ => new AppButton(ButtonKind.Outline))];
        private readonly AppButton _schedule = new(ButtonKind.Primary) { Icon = "\uE7E8" };
        private readonly AppButton _cancelExisting = new(ButtonKind.Ghost);
        private readonly AppButton _cancel = new(ButtonKind.Danger) { Icon = "\uE711" };
        private readonly AppButton _github = new(ButtonKind.Ghost) { AlignRight = true };

        private readonly Label _title = NewLabel(ContentAlignment.MiddleLeft);
        private readonly Label _totalCaption = NewLabel(ContentAlignment.MiddleLeft);
        private readonly Label _totalValue = NewLabel(ContentAlignment.MiddleRight);
        private readonly Label _targetCaption = NewLabel(ContentAlignment.MiddleLeft);
        private readonly Label _targetValue = NewLabel(ContentAlignment.MiddleRight);
        private readonly Label _activeTarget = NewLabel(ContentAlignment.MiddleCenter);
        private readonly Label _activeHint = NewLabel(ContentAlignment.MiddleCenter);
        private readonly Label _statusLabel = NewLabel(ContentAlignment.MiddleCenter);
        private readonly Label _version = NewLabel(ContentAlignment.MiddleLeft);
        private readonly Dictionary<Label, string> _fieldLabels = [];

        private readonly CountdownRing _ring = new();
        private readonly ContextMenuStrip _languageMenu = new() { Renderer = new MenuRenderer() };
        private readonly ContextMenuStrip _themeMenu = new() { Renderer = new MenuRenderer() };
        private readonly ToolTip _tips = new();

        internal ContextMenuStrip LanguageMenu => _languageMenu;

        private TableLayoutPanel _setupPage = null!;
        private TableLayoutPanel _activePage = null!;
        private TableLayoutPanel _durationPage = null!;
        private TableLayoutPanel _clockPage = null!;

        private void BuildLayout()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font(Drawing.TextFont, 10F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 550);
            using (Stream icon = typeof(Form1).Assembly.GetManifestResourceStream("app.ico")!) Icon = new Icon(icon);

            _title.Font = new Font(Drawing.BoldFont, 11.5F);
            _totalValue.Font = _targetValue.Font = new Font(Drawing.BoldFont, 10F);
            _activeTarget.Font = new Font(Drawing.BoldFont, 13F);
            _activeHint.Font = _statusLabel.Font = _version.Font = _github.Font = new Font(Drawing.TextFont, 9F);
            _schedule.Font = _cancel.Font = new Font(Drawing.BoldFont, 11.5F);
            _ring.Font = new Font(Drawing.TextFont, 27F);
            _version.Text = $"v{Application.ProductVersion}";

            TableLayoutPanel header = Grid([Fill, 112, 36], [Fill], _title, _languageButton, _themeButton);
            TableLayoutPanel footer = Grid([Fill, 150], [Fill], _version, _github);

            var tabs = Grid([Fill, 8, Fill], [Fill], _durationTab, null, _clockTab);

            var presets = Grid([Fill, 8, Fill, 8, Fill, 8, Fill], [Fill],
                _presets[0], null, _presets[1], null, _presets[2], null, _presets[3]);
            _durationPage = Grid([Fill], [36, 14, Fill], presets, null, Grid([Fill, 12, Fill, 12, Fill], [24, Fill],
                Field("field.hours"), null, Field("field.minutes"), null, Field("field.seconds"),
                Big(_hours), null, Big(_minutes), null, Big(_seconds)));

            var colon = NewLabel(ContentAlignment.MiddleCenter);
            colon.Text = ":";
            colon.Font = new Font(Drawing.BoldFont, 20F);
            _clockPage = Grid([Fill], [25, Fill, 25], null, Grid([Fill, 24, Fill], [24, Fill],
                Field("field.clockHour"), null, Field("field.clockMinute"),
                Big(_clockHour), colon, Big(_clockMinute)), null);

            var pages = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            pages.Controls.AddRange([_durationPage, _clockPage]);

            var summary = new Card { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 8) };
            summary.Controls.Add(Grid([Fill, Fill], [Fill, Fill], _totalCaption, _totalValue, _targetCaption, _targetValue));

            _setupPage = Grid([Fill], [40, 18, 138, 18, 72, 18, 50, 8, 34, Fill],
                tabs, null, pages, null, summary, null, _schedule, null, _cancelExisting, null);

            _activePage = Grid([Fill], [Fill, 12, 30, 12, 50, 8, 70], _ring, null, _activeTarget, null, _cancel, null, _activeHint);

            var body = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            body.Controls.AddRange([_setupPage, _activePage]);

            TableLayoutPanel root = Grid([Fill], [40, 14, Fill, 38, 30], header, null, body, _statusLabel, footer);
            root.Padding = new Padding(24, 14, 24, 12);
            Controls.Add(root);

            WireEvents();
            BuildMenus();
            ResumeLayout(performLayout: true);
        }

        private void WireEvents()
        {
            foreach (NumberBox box in new[] { _hours, _minutes, _seconds, _clockHour, _clockMinute }) box.ValueChanged += (_, _) => ValuesChanged();
            foreach ((AppButton button, int seconds) in _presets.Zip(PresetSeconds)) button.Click += (_, _) => SetDuration(seconds);
            _durationTab.Click += (_, _) => SetMode(TimerMode.Duration);
            _clockTab.Click += (_, _) => SetMode(TimerMode.Clock);
            _schedule.Click += (_, _) => ScheduleShutdown();
            _cancel.Click += (_, _) => CancelShutdown();
            _cancelExisting.Click += (_, _) => CancelShutdown();
            _github.Click += (_, _) => OpenRepository();
            _languageButton.Click += (_, _) => OpenBelow(_languageMenu, _languageButton);
            _themeButton.Click += (_, _) => OpenBelow(_themeMenu, _themeButton);
        }

        /// <summary>Opens towards the left, so that the menu stays inside the window.</summary>
        private static void OpenBelow(ContextMenuStrip menu, Control button) =>
            menu.Show(button, new Point(button.Width, button.Height), ToolStripDropDownDirection.BelowLeft);

        private void BuildMenus()
        {
            foreach (string language in Localizer.Languages)
            {
                _languageMenu.Items.Add(new ToolStripMenuItem(Localizer.NativeName(language), null, (_, _) => SetLanguage(language)) { Tag = language });
            }
            foreach (ThemeMode theme in Enum.GetValues<ThemeMode>())
            {
                _themeMenu.Items.Add(new ToolStripMenuItem("", null, (_, _) => SetTheme(theme)) { Tag = theme });
            }
        }

        private void ApplyLanguage()
        {
            Text = _title.Text = _texts["app.title"];
            _languageButton.Text = Localizer.NativeName(_texts.Language);
            _languageButton.AccessibleName = $"{_texts["menu.language"]}: {_languageButton.Text}";
            _themeButton.AccessibleName = _texts["menu.theme"];
            _tips.SetToolTip(_languageButton, _texts["menu.language"]);
            _tips.SetToolTip(_themeButton, _texts["menu.theme"]);
            _tips.SetToolTip(_github, RepositoryUrl);

            _durationTab.Text = _texts["mode.duration"];
            _clockTab.Text = _texts["mode.clock"];
            foreach ((AppButton button, int seconds) in _presets.Zip(PresetSeconds)) button.Text = _texts.Duration(seconds);
            foreach ((Label label, string key) in _fieldLabels) label.Text = _texts[key];
            _hours.SetAccessibleName(_texts["field.hours"]);
            _minutes.SetAccessibleName(_texts["field.minutes"]);
            _seconds.SetAccessibleName(_texts["field.seconds"]);
            _clockHour.SetAccessibleName(_texts["field.clockHour"]);
            _clockMinute.SetAccessibleName(_texts["field.clockMinute"]);

            _totalCaption.Text = _texts["info.total"];
            _targetCaption.Text = _texts["info.shutdownAt"];
            _schedule.Text = _texts["action.schedule"];
            _cancel.Text = _texts["action.cancel"];
            _cancelExisting.Text = _texts["action.cancelExisting"];
            _activeHint.Text = _texts["active.hint"];
            _github.Text = _texts["footer.github"];

            foreach (ToolStripMenuItem item in _languageMenu.Items) item.Checked = Equals(item.Tag, _texts.Language);
            foreach (ToolStripMenuItem item in _themeMenu.Items) item.Text = _texts[$"theme.{item.Tag!.ToString()!.ToLowerInvariant()}"];
            RefreshPages();
        }

        private void ApplyTheme()
        {
            Palette.Use(_settings.Theme);
            Palette p = Palette.Current;
            BackColor = p.Window;
            ForeColor = p.Text;
            Paint(this);
            foreach (Label label in _fieldLabels.Keys.Concat([_totalCaption, _targetCaption, _activeHint, _version])) label.ForeColor = p.Muted;
            foreach (ToolStripMenuItem item in _themeMenu.Items) item.Checked = Equals(item.Tag, _settings.Theme);
            if (IsHandleCreated) Drawing.UseDarkTitleBar(this, p.IsDark);
            RefreshStatus();
            Invalidate(invalidateChildren: true);

            static void Paint(Control parent)
            {
                foreach (Control control in parent.Controls)
                {
                    control.BackColor = Drawing.SurfaceOf(control);
                    if (control is Label) control.ForeColor = Palette.Current.Text;
                    if (control is NumberBox box) box.ApplyTheme();
                    else Paint(control);
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Drawing.UseDarkTitleBar(this, Palette.Current.IsDark);
        }

        /// <summary>Shows the page that matches the current state.</summary>
        private void RefreshPages()
        {
            bool byDuration = _settings.Mode == TimerMode.Duration;
            _durationTab.Selected = byDuration;
            _clockTab.Selected = !byDuration;
            _durationPage.Visible = byDuration;
            _clockPage.Visible = !byDuration;
            _setupPage.Visible = !IsScheduled;
            _activePage.Visible = IsScheduled;
            RefreshTime();
        }

        /// <summary>Runs several times a second: moves the countdown, or the shutdown time shown while entering.</summary>
        private void RefreshTime()
        {
            DateTimeOffset now = _now();
            if (_settings is { ScheduledFor: { } end, ScheduledAt: { } start })
            {
                // Still running a minute later: something else cancelled the shutdown.
                if (now - end > TimeSpan.FromMinutes(1))
                {
                    SetStatus(null);
                    LeaveCountdown();
                    return;
                }
                int left = Schedule.SecondsUntil(now, end);
                _ring.Display(Schedule.FormatCountdown(left), _texts[left > 0 ? "active.remaining" : "active.shuttingDown"],
                    (end - now) / (end - start));
                _activeTarget.Text = _texts.Format("active.shutdownAt", _texts.Moment(now, end));
                return;
            }

            DateTimeOffset? target = Target(now);
            int total = target is { } t ? Schedule.SecondsUntil(now, t) : 0;
            _totalValue.Text = _texts.Duration(total);
            _targetValue.Text = target is { } moment ? _texts.Moment(now, moment) : "–";
            foreach ((AppButton button, int seconds) in _presets.Zip(PresetSeconds))
            {
                bool selected = Schedule.TotalSeconds(_hours.Value, _minutes.Value, _seconds.Value) == seconds;
                if (button.Selected != selected) button.Selected = selected;
            }
            if (_schedule.Enabled != target is not null) _schedule.Enabled = target is not null;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            bool nothingEntered = !IsScheduled && !_schedule.Enabled;
            _statusLabel.Text = _status?.Invoke() ?? (nothingEntered ? _texts["status.zero"] : "");
            _statusLabel.ForeColor = _statusKind switch
            {
                StatusKind.Error => Palette.Current.ErrorText,
                StatusKind.Success => Palette.Current.SuccessText,
                _ => Palette.Current.Muted,
            };
        }

        private const int Fill = 0;

        /// <summary>A table filled row by row; sizes are in pixels at 100 % scale, and Fill shares what is left.</summary>
        private static TableLayoutPanel Grid(int[] columns, int[] rows, params Control?[] cells)
        {
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = columns.Length, RowCount = rows.Length };
            foreach (int size in columns) grid.ColumnStyles.Add(size == Fill ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.Absolute, size));
            foreach (int size in rows) grid.RowStyles.Add(size == Fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, size));
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] is { } control) grid.Controls.Add(control, i % columns.Length, i / columns.Length);
            }
            return grid;
        }

        private Label Field(string key)
        {
            Label label = NewLabel(ContentAlignment.TopLeft);
            _fieldLabels.Add(label, key);
            return label;
        }

        private static NumberBox Big(NumberBox box)
        {
            box.Font = new Font(Drawing.TextFont, 20F);
            box.Margin = Padding.Empty;
            return box;
        }

        private static Label NewLabel(ContentAlignment alignment) => new()
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = alignment, UseMnemonic = false,
        };
    }
}
