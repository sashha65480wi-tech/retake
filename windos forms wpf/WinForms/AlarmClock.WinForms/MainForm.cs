using AlarmClock.Core;

namespace AlarmClock.WinForms;

public sealed class MainForm : Form
{
    private readonly AlarmSettings _settings = SettingsService.Load();
    private readonly AnalogClockControl _analogClock = new();
    private readonly Label _clock = new();
    private readonly Label _date = new();
    private readonly Label _status = new();
    private readonly DateTimePicker _time = new();
    private readonly CheckBox _enabled = new();
    private readonly CheckBox _daily = new();
    private readonly CheckBox _dark = new();
    private readonly NumericUpDown _duration = new();
    private readonly Button _sound = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private readonly AlarmSoundService _soundService = new();
    private bool _isRinging;
    private string? _lastMinuteKey;

    public MainForm()
    {
        Text = "Будильник — Windows Forms";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 520);
        Size = new Size(980, 600);
        Font = new Font("Segoe UI", 10);
        BuildInterface();
        LoadSettingsToControls();
        ApplyTheme();
        UpdateClock();
        _timer.Tick += (_, _) => UpdateClock();
        _timer.Start();
    }

    private void BuildInterface()
    {
        // Основная компоновка: аналоговые часы слева, настройки и цифровое время справа.
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(18),
            ColumnCount = 2, RowCount = 1
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _analogClock.Dock = DockStyle.Fill;
        _analogClock.Margin = new Padding(0, 8, 18, 8);
        root.Controls.Add(_analogClock, 0, 0);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(8, 10, 4, 8),
            ColumnCount = 1, RowCount = 7
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _clock.Dock = DockStyle.Fill;
        _clock.Font = new Font("Segoe UI", 34, FontStyle.Bold);
        _clock.TextAlign = ContentAlignment.MiddleCenter;
        _date.Dock = DockStyle.Fill;
        _date.TextAlign = ContentAlignment.MiddleCenter;

        var timePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _time.Format = DateTimePickerFormat.Time;
        _time.ShowUpDown = true;
        _enabled.Text = "Будильник включён";
        _enabled.AutoSize = true;
        timePanel.Controls.AddRange(new Control[] { new Label { Text = "Время:", AutoSize = true, Padding = new Padding(0, 7, 8, 0) }, _time, _enabled });

        _daily.Text = "Повторять ежедневно";
        _daily.AutoSize = true;
        _sound.Text = "Выбрать WAV-файл…";
        _sound.AutoSize = true;
        _sound.Click += ChooseSound;
        var soundPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
        soundPanel.Controls.AddRange(new Control[] { _daily, _sound });

        var durationPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
        _duration.Minimum = 1; _duration.Maximum = 300; _duration.Width = 80;
        durationPanel.Controls.AddRange(new Control[] { new Label { Text = "Длительность сигнала (сек.):", AutoSize = true, Padding = new Padding(0, 7, 8, 0) }, _duration });

        _dark.Text = "Тёмная тема";
        _dark.AutoSize = true;
        _dark.CheckedChanged += (_, _) => { _settings.DarkTheme = _dark.Checked; ApplyTheme(); SaveSettings(); };
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleCenter;
        _status.Font = new Font(Font, FontStyle.Bold);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var stop = new Button { Text = "Остановить звук", AutoSize = true };
        stop.Click += (_, _) => _soundService.Stop();
        var save = new Button { Text = "Сохранить настройки", AutoSize = true };
        save.Click += (_, _) => { SaveSettings(); MessageBox.Show(this, "Настройки сохранены.", "Будильник"); };
        buttons.Controls.AddRange(new Control[] { stop, save, _dark });

        _enabled.CheckedChanged += (_, _) => { UpdateStatus(); SaveSettings(); };
        _daily.CheckedChanged += (_, _) => { UpdateStatus(); SaveSettings(); };
        _time.ValueChanged += (_, _) => { UpdateStatus(); SaveSettings(); };
        _duration.ValueChanged += (_, _) => SaveSettings();

        layout.Controls.Add(_clock, 0, 0);
        layout.Controls.Add(_date, 0, 1);
        layout.Controls.Add(timePanel, 0, 2);
        layout.Controls.Add(soundPanel, 0, 3);
        layout.Controls.Add(durationPanel, 0, 4);
        layout.Controls.Add(_status, 0, 5);
        layout.Controls.Add(buttons, 0, 6);
        root.Controls.Add(layout, 1, 0);
        Controls.Add(root);
    }

    private void LoadSettingsToControls()
    {
        _enabled.Checked = _settings.Enabled;
        _daily.Checked = _settings.RepeatDaily;
        _time.Value = DateTime.Today.AddHours(_settings.Hour).AddMinutes(_settings.Minute);
        _duration.Value = _settings.DurationSeconds;
        _dark.Checked = _settings.DarkTheme;
        UpdateStatus();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        _clock.Text = now.ToString("HH:mm:ss");
        _date.Text = now.ToString("dddd, d MMMM yyyy");
        _analogClock.Time = now;
        CheckAlarm(now);
    }

    private void CheckAlarm(DateTime now)
    {
        if (!_enabled.Checked || _isRinging) return;
        if (now.Hour != _settings.Hour || now.Minute != _settings.Minute) return;

        var key = now.ToString("yyyyMMddHHmm");
        if (_lastMinuteKey == key || (_settings.LastTriggered?.ToString("yyyyMMddHHmm") == key)) return;
        _lastMinuteKey = key;
        _settings.LastTriggered = now;
        SaveSettings();
        _ = RingAsync();
    }

    private async Task RingAsync()
    {
        _isRinging = true;
        try
        {
            var soundTask = _soundService.PlayAsync(_settings.SoundPath, _settings.DurationSeconds);
            MessageBox.Show(this, $"Время вставать! Сейчас {DateTime.Now:HH:mm}", "Будильник",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _soundService.Stop();
            await soundTask;
        }
        finally
        {
            _isRinging = false;
            if (!_daily.Checked)
            {
                _enabled.Checked = false;
                SaveSettings();
            }
        }
    }

    private void ChooseSound(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "WAV audio (*.wav)|*.wav", Title = "Выберите звук будильника" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _settings.SoundPath = dialog.FileName;
            _sound.Text = Path.GetFileName(dialog.FileName);
            SaveSettings();
        }
    }

    private void UpdateStatus() => _status.Text = _enabled.Checked
        ? $"Будильник установлен на {_time.Value:HH:mm}" + (_daily.Checked ? " · ежедневно" : " · один раз")
        : "Будильник выключен";

    private void SaveSettings()
    {
        _settings.Enabled = _enabled.Checked;
        _settings.Hour = _time.Value.Hour;
        _settings.Minute = _time.Value.Minute;
        _settings.RepeatDaily = _daily.Checked;
        _settings.DurationSeconds = (int)_duration.Value;
        _settings.DarkTheme = _dark.Checked;
        try { SettingsService.Save(_settings); }
        catch (Exception ex) { _status.Text = $"Не удалось сохранить настройки: {ex.Message}"; }
    }

    private void ApplyTheme()
    {
        BackColor = _settings.DarkTheme ? Color.FromArgb(25, 27, 38) : SystemColors.Control;
        ForeColor = _settings.DarkTheme ? Color.White : SystemColors.ControlText;
        foreach (Control control in Controls)
            ApplyThemeToChildren(control);
    }

    private void ApplyThemeToChildren(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            child.ForeColor = ForeColor;
            if (child is not Button and not DateTimePicker and not NumericUpDown)
                child.BackColor = BackColor;
            ApplyThemeToChildren(child);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveSettings();
        _timer.Stop();
        _soundService.Dispose();
        base.OnFormClosing(e);
    }
}