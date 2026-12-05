using AlarmClock.Core;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Windows.Media;
using System.Windows.Threading;

namespace AlarmClock.WPF;

public partial class MainWindow : Window
{
    private readonly AlarmSettings _settings = SettingsService.Load();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly AlarmSoundService _soundService = new();
    private bool _isRinging;
    private string? _lastMinuteKey;

    public MainWindow()
    {
        InitializeComponent();
        LoadSettings();
        ApplyTheme();
        UpdateClock();
        _timer.Tick += (_, _) => UpdateClock();
        _timer.Start();
    }

    private void LoadSettings()
    {
        HourBox.Text = _settings.Hour.ToString("00");
        MinuteBox.Text = _settings.Minute.ToString("00");
        EnabledBox.IsChecked = _settings.Enabled;
        DailyBox.IsChecked = _settings.RepeatDaily;
        DurationBox.Text = _settings.DurationSeconds.ToString();
        DarkBox.IsChecked = _settings.DarkTheme;
        SoundText.Text = string.IsNullOrWhiteSpace(_settings.SoundPath) ? "Системный звук" : Path.GetFileName(_settings.SoundPath);
        UpdateStatus();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("HH:mm:ss");
        DateText.Text = now.ToString("dddd, d MMMM yyyy", new System.Globalization.CultureInfo("ru-RU"));
        AnalogClock.Time = now;
        CheckAlarm(now);
    }

    private void CheckAlarm(DateTime now)
    {
        if (EnabledBox.IsChecked != true || _isRinging || !TryReadTime(out int hour, out int minute)) return;
        if (now.Hour != hour || now.Minute != minute) return;
        string key = now.ToString("yyyyMMddHHmm");
        if (_lastMinuteKey == key || _settings.LastTriggered?.ToString("yyyyMMddHHmm") == key) return;
        _lastMinuteKey = key;
        _settings.LastTriggered = now;
        SaveSettingsInternal();
        _ = RingAsync();
    }

    private async Task RingAsync()
    {
        _isRinging = true;
        try
        {
            var soundTask = _soundService.PlayAsync(_settings.SoundPath, _settings.DurationSeconds);
            MessageBox.Show(this, $"Время вставать! Сейчас {DateTime.Now:HH:mm}", "Будильник",
                MessageBoxButton.OK, MessageBoxImage.Information);
            _soundService.Stop();
            await soundTask;
        }
        finally
        {
            _isRinging = false;
            if (DailyBox.IsChecked != true)
            {
                EnabledBox.IsChecked = false;
                SaveSettingsInternal();
                UpdateStatus();
            }
        }
    }

    private void ChooseSound_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "WAV audio (*.wav)|*.wav", Title = "Выберите звук будильника" };
        if (dialog.ShowDialog() == true)
        {
            _settings.SoundPath = dialog.FileName;
            SoundText.Text = Path.GetFileName(dialog.FileName);
            SaveSettingsInternal();
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadTime(out _, out _))
        {
            MessageBox.Show(this, "Введите корректное время: часы 0–23, минуты 0–59.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!int.TryParse(DurationBox.Text, out int duration) || duration is < 1 or > 300)
        {
            MessageBox.Show(this, "Длительность должна быть от 1 до 300 секунд.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        SaveSettingsInternal();
        UpdateStatus();
        MessageBox.Show(this, "Настройки сохранены.", "Будильник");
    }

    private void SaveSettingsInternal()
    {
        if (TryReadTime(out int hour, out int minute)) { _settings.Hour = hour; _settings.Minute = minute; }
        _settings.Enabled = EnabledBox.IsChecked == true;
        _settings.RepeatDaily = DailyBox.IsChecked == true;
        if (int.TryParse(DurationBox.Text, out int duration)) _settings.DurationSeconds = Math.Clamp(duration, 1, 300);
        _settings.DarkTheme = DarkBox.IsChecked == true;
        try { SettingsService.Save(_settings); }
        catch (Exception ex) { MessageBox.Show(this, $"Не удалось сохранить настройки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private bool TryReadTime(out int hour, out int minute)
    {
        hour = 0;
        minute = 0;

        bool validHour = int.TryParse(HourBox.Text, out hour) && hour is >= 0 and <= 23;
        bool validMinute = int.TryParse(MinuteBox.Text, out minute) && minute is >= 0 and <= 59;

        return validHour && validMinute;
    }

    private void UpdateStatus()
    {
        StatusText.Text = EnabledBox.IsChecked == true && TryReadTime(out int h, out int m)
            ? $"Будильник установлен на {h:00}:{m:00}" + (DailyBox.IsChecked == true ? " · ежедневно" : " · один раз")
            : "Будильник выключен или время задано неверно";
    }

    private void Theme_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        _settings.DarkTheme = DarkBox.IsChecked == true;
        ApplyTheme();
        SaveSettingsInternal();
    }

    private void ApplyTheme()
    {
        bool dark = _settings.DarkTheme;
        Background = new SolidColorBrush(dark ? Color.FromRgb(25, 27, 38) : Color.FromRgb(242, 244, 250));
        Foreground = new SolidColorBrush(dark ? Colors.White : Color.FromRgb(34, 40, 58));
        foreach (var border in FindVisualChildren<Border>(this))
            if (border.CornerRadius.TopLeft > 0)
                border.Background = new SolidColorBrush(dark ? Color.FromRgb(38, 42, 58) : Colors.White);
        foreach (var text in FindVisualChildren<System.Windows.Controls.TextBlock>(this))
            if (text.Foreground is SolidColorBrush brush && brush.Color == Color.FromRgb(34, 40, 58))
                text.Foreground = new SolidColorBrush(dark ? Colors.White : Color.FromRgb(34, 40, 58));
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed) yield return typed;
            foreach (var nested in FindVisualChildren<T>(child)) yield return nested;
        }
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => _soundService.Stop();

    protected override void OnClosed(EventArgs e)
    {
        SaveSettingsInternal();
        _timer.Stop();
        _soundService.Dispose();
        base.OnClosed(e);
    }
}
