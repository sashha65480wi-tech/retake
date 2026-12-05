namespace AlarmClock.Core;

public sealed class AlarmSettings
{
    public bool Enabled { get; set; }
    public int Hour { get; set; } = 7;
    public int Minute { get; set; }
    public bool RepeatDaily { get; set; } = true;
    public string? SoundPath { get; set; }
    public int DurationSeconds { get; set; } = 30;
    public bool DarkTheme { get; set; } = true;
    public DateTime? LastTriggered { get; set; }

    public void Normalize()
    {
        Hour = Math.Clamp(Hour, 0, 23);
        Minute = Math.Clamp(Minute, 0, 59);
        DurationSeconds = Math.Clamp(DurationSeconds, 1, 300);
    }
}