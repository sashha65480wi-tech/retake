using System.Media;

namespace AlarmClock.Core;

/// <summary>
/// Воспроизводит WAV-файл или системный сигнал в течение заданного времени.
/// SoundPlayer не поддерживает регулировку громкости; для неё нужна отдельная
/// аудиобиблиотека (например, NAudio) или системный микшер Windows.
/// </summary>
public sealed class AlarmSoundService : IDisposable
{
    private SoundPlayer? _player;
    private CancellationTokenSource? _cancellation;

    public async Task PlayAsync(string? wavPath, int durationSeconds)
    {
        Stop();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        durationSeconds = Math.Clamp(durationSeconds, 1, 300);

        try
        {
            if (!string.IsNullOrWhiteSpace(wavPath) && File.Exists(wavPath))
            {
                _player = new SoundPlayer(wavPath);
                _player.Load();
                _player.Play();
                await Task.Delay(TimeSpan.FromSeconds(durationSeconds), token);
            }
            else
            {
                var until = DateTime.UtcNow.AddSeconds(durationSeconds);
                while (DateTime.UtcNow < until)
                {
                    token.ThrowIfCancellationRequested();
                    SystemSounds.Exclamation.Play();
                    await Task.Delay(1500, token);
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            _player?.Stop();
            _player?.Dispose();
            _player = null;
            _cancellation?.Dispose();
            _cancellation = null;
        }
    }

    public void Stop()
    {
        _cancellation?.Cancel();
        _player?.Stop();
    }

    public void Dispose()
    {
        Stop();
        _player?.Dispose();
        _player = null;
        _cancellation?.Dispose();
        _cancellation = null;
    }
}