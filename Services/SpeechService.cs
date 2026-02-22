using System.Speech.Synthesis;

namespace TextExtractorWin.Services;

public class SpeechService : IDisposable
{
    private bool _disposed;
    private SpeechSynthesizer? _currentSynth;
    private Thread? _speechThread;
    private readonly object _lock = new();

    // Cache voices to avoid repeated COM calls
    private List<InstalledVoice>? _cachedVoices;

    public IReadOnlyList<InstalledVoice> AvailableVoices
    {
        get
        {
            if (_cachedVoices == null)
            {
                try
                {
                    using var synth = new SpeechSynthesizer();
                    _cachedVoices = synth.GetInstalledVoices()
                        .Where(v => v.Enabled)
                        .ToList();
                }
                catch
                {
                    _cachedVoices = new List<InstalledVoice>();
                }
            }
            return _cachedVoices;
        }
    }

    public SpeechService()
    {
    }

    public void Speak(string text, double rate = 1.0, string? voiceName = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        // Stop any current speech
        Stop();

        // Convert rate: 0.5-3.0 -> -10 to 10
        int speechRate = (int)Math.Round((rate - 1.0) * 4);
        speechRate = Math.Clamp(speechRate, -10, 10);

        _speechThread = new Thread(() =>
        {
            try
            {
                var synth = new SpeechSynthesizer();
                lock (_lock)
                {
                    _currentSynth = synth;
                }

                synth.SetOutputToDefaultAudioDevice();
                synth.Rate = speechRate;

                if (!string.IsNullOrEmpty(voiceName))
                {
                    try
                    {
                        synth.SelectVoice(voiceName);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"SpeechService: SelectVoice('{voiceName}') failed: {ex.Message}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"SpeechService: Speaking with voice '{synth.Voice.Name}'");
                synth.Speak(text);

                lock (_lock)
                {
                    _currentSynth = null;
                }
                synth.Dispose();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SpeechService ERROR: {ex.Message}");
            }
        });

        _speechThread.SetApartmentState(ApartmentState.STA);
        _speechThread.IsBackground = true;
        _speechThread.Start();
    }

    public Task SpeakAsync(string text, double rate = 1.0, string? voiceName = null)
    {
        return Task.Run(() => Speak(text, rate, voiceName));
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (_currentSynth != null)
            {
                try
                {
                    _currentSynth.SpeakAsyncCancelAll();
                    _currentSynth.Dispose();
                }
                catch { }
                _currentSynth = null;
            }
        }

        if (_speechThread?.IsAlive == true)
        {
            _speechThread.Join(500);
        }
        _speechThread = null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
