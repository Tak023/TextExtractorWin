using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Diagnostics;

namespace TextExtractorWin.Services;

public class SpeechService : IDisposable
{
    private bool _disposed;
    private SpeechSynthesizer? _currentSynth;
    private Thread? _speechThread;
    private readonly object _lock = new();
    private string? _tempWavPath;

    // Cache voices to avoid repeated COM calls
    private List<InstalledVoice>? _cachedVoices;

    // Kokoro TTS for high-quality voices
    private readonly KokoroService _kokoroService = new();
    public KokoroService Kokoro => _kokoroService;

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
        // Pre-initialize Kokoro model in background to eliminate first-use latency
        if (_kokoroService.IsModelDownloaded)
        {
            Task.Run(() =>
            {
                Debug.WriteLine("SpeechService: Pre-initializing Kokoro model...");
                _kokoroService.Initialize();
                Debug.WriteLine("SpeechService: Kokoro model ready");
            });
        }
    }

    public void Speak(string text, double rate = 1.0, string? voiceName = null)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        // Stop any current speech
        Stop();

        // Route to Kokoro for kokoro-* voices
        if (KokoroService.IsKokoroVoice(voiceName))
        {
            SpeakWithKokoro(text, rate, voiceName!);
            return;
        }

        // --- Existing Windows TTS code (unchanged) ---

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
                        Debug.WriteLine($"SpeechService: SelectVoice('{voiceName}') failed: {ex.Message}");
                    }
                }

                Debug.WriteLine($"SpeechService: Speaking with voice '{synth.Voice.Name}'");
                synth.Speak(text);

                lock (_lock)
                {
                    _currentSynth = null;
                }
                synth.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SpeechService ERROR: {ex.Message}");
            }
        });

        _speechThread.SetApartmentState(ApartmentState.STA);
        _speechThread.IsBackground = true;
        _speechThread.Start();
    }

    private void SpeakWithKokoro(string text, double rate, string voiceId)
    {
        var speakerId = KokoroService.GetSpeakerId(voiceId);
        if (speakerId < 0)
        {
            Debug.WriteLine($"SpeechService: Unknown Kokoro voice '{voiceId}'");
            return;
        }

        if (!_kokoroService.IsModelDownloaded)
        {
            Debug.WriteLine("SpeechService: Kokoro model not downloaded");
            return;
        }

        _speechThread = new Thread(() =>
        {
            try
            {
                var wavPath = _kokoroService.SynthesizeToFile(text, speakerId, (float)rate);
                if (wavPath == null) return;

                lock (_lock) { _tempWavPath = wavPath; }

                PlaySound(wavPath, IntPtr.Zero, SND_FILENAME | SND_SYNC | SND_NODEFAULT);

                // Cleanup temp file after playback
                lock (_lock)
                {
                    if (_tempWavPath == wavPath)
                    {
                        try { File.Delete(wavPath); } catch { }
                        _tempWavPath = null;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SpeechService Kokoro ERROR: {ex.Message}");
            }
        });

        _speechThread.IsBackground = true;
        _speechThread.Start();
    }

    public Task SpeakAsync(string text, double rate = 1.0, string? voiceName = null)
    {
        return Task.Run(() => Speak(text, rate, voiceName));
    }

    public void Stop()
    {
        // Stop PlaySound playback (for Kokoro)
        PlaySound(null, IntPtr.Zero, 0);

        // Stop System.Speech synthesizer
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

        // Cleanup any temp WAV file
        lock (_lock)
        {
            if (_tempWavPath != null)
            {
                try { File.Delete(_tempWavPath); } catch { }
                _tempWavPath = null;
            }
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _kokoroService.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }

    // --- PlaySound P/Invoke for Kokoro WAV playback ---

    private const uint SND_SYNC = 0x0000;
    private const uint SND_FILENAME = 0x00020000;
    private const uint SND_NODEFAULT = 0x0002;

    [DllImport("winmm.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(string? pszSound, IntPtr hmod, uint fdwSound);
}
