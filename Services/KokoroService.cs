using System.Diagnostics;
using System.Net.Http;
using SherpaOnnx;

namespace TextExtractorWin.Services;

/// <summary>
/// Manages Kokoro TTS — a free, high-quality neural text-to-speech engine with multiple voices.
/// Downloads a ~330MB model once, then runs entirely offline.
/// </summary>
public class KokoroService : IDisposable
{
    private const string ModelArchiveUrl =
        "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-en-v0_19.tar.bz2";

    public record Voice(string Id, string DisplayName, int SpeakerId);

    public static readonly Voice[] Voices =
    [
        new("kokoro-af_bella",    "Bella (Female)",            1),
        new("kokoro-af_nicole",   "Nicole (Female)",           2),
        new("kokoro-af_sarah",    "Sarah (Female)",            3),
        new("kokoro-af_sky",      "Sky (Female)",              4),
        new("kokoro-am_adam",     "Adam (Male)",               5),
        new("kokoro-am_michael",  "Michael (Male)",            6),
        new("kokoro-bf_emma",     "Emma (Female, British)",    7),
        new("kokoro-bf_isabella", "Isabella (Female, British)", 8),
        new("kokoro-bm_george",   "George (Male, British)",    9),
        new("kokoro-bm_lewis",    "Lewis (Male, British)",    10),
    ];

    private readonly string _baseDir;
    private readonly string _modelDir;
    private OfflineTts? _tts;
    private bool _initFailed;
    private readonly object _initLock = new();

    public KokoroService()
    {
        _baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TextExtractorWin", "kokoro");
        _modelDir = Path.Combine(_baseDir, "kokoro-en-v0_19");
    }

    public bool IsModelDownloaded =>
        File.Exists(Path.Combine(_modelDir, "model.onnx")) &&
        File.Exists(Path.Combine(_modelDir, "voices.bin")) &&
        File.Exists(Path.Combine(_modelDir, "tokens.txt")) &&
        Directory.Exists(Path.Combine(_modelDir, "espeak-ng-data"));

    public static int GetSpeakerId(string voiceId)
    {
        var voice = Voices.FirstOrDefault(v => v.Id == voiceId);
        return voice?.SpeakerId ?? -1;
    }

    public static bool IsKokoroVoice(string? voiceId) =>
        voiceId != null && voiceId.StartsWith("kokoro-");

    /// <summary>
    /// Pre-initialize the ONNX model in background. Call at app startup to eliminate first-use delay.
    /// </summary>
    public void Initialize()
    {
        EnsureInitialized();
    }

    private OfflineTts? EnsureInitialized()
    {
        if (_tts != null) return _tts;
        if (_initFailed || !IsModelDownloaded) return null;

        lock (_initLock)
        {
            if (_tts != null) return _tts;

            try
            {
                var config = new OfflineTtsConfig();
                config.Model.Kokoro.Model = Path.Combine(_modelDir, "model.onnx");
                config.Model.Kokoro.Voices = Path.Combine(_modelDir, "voices.bin");
                config.Model.Kokoro.Tokens = Path.Combine(_modelDir, "tokens.txt");
                config.Model.Kokoro.DataDir = Path.Combine(_modelDir, "espeak-ng-data");
                config.Model.NumThreads = 4;
                config.Model.Provider = "cpu";
                config.MaxNumSentences = 2;

                _tts = new OfflineTts(config);
                Debug.WriteLine("KokoroService: Initialized successfully");
                return _tts;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"KokoroService: Init failed: {ex.Message}");
                _initFailed = true;
                return null;
            }
        }
    }

    /// <summary>
    /// Synthesizes text to a WAV file. Returns the file path, or null on failure.
    /// </summary>
    public string? SynthesizeToFile(string text, int speakerId, float speed)
    {
        var tts = EnsureInitialized();
        if (tts == null) return null;

        try
        {
            var audio = tts.Generate(text, speed, speakerId);
            var outputPath = Path.Combine(Path.GetTempPath(), $"kokoro_{Guid.NewGuid()}.wav");
            audio.SaveToWaveFile(outputPath);
            return outputPath;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"KokoroService: Synthesis failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Downloads the Kokoro voice model (~330MB). One-time download.
    /// </summary>
    public async Task DownloadModelAsync(IProgress<(string Status, double Progress)>? progress = null)
    {
        Directory.CreateDirectory(_baseDir);

        var archivePath = Path.Combine(_baseDir, "kokoro-en-v0_19.tar.bz2");

        try
        {
            using var http = new HttpClient();
            http.Timeout = TimeSpan.FromMinutes(30);

            // Download archive
            progress?.Report(("Downloading Kokoro voice model (~330MB)...", 0.0));

            using var response = await http.GetAsync(ModelArchiveUrl, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1;

            await using var stream = await response.Content.ReadAsStreamAsync();
            await using var fileStream = File.Create(archivePath);

            var buffer = new byte[81920];
            long bytesRead = 0;
            int read;

            while ((read = await stream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read));
                bytesRead += read;

                if (totalBytes > 0)
                {
                    var downloadProgress = (double)bytesRead / totalBytes;
                    progress?.Report((
                        $"Downloading... {bytesRead / 1024 / 1024}MB / {totalBytes / 1024 / 1024}MB",
                        downloadProgress * 0.90));
                }
            }

            fileStream.Close();

            // Extract archive using Windows built-in tar command
            progress?.Report(("Extracting voice model (this may take a moment)...", 0.90));

            var tarProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "tar",
                Arguments = $"-xjf \"{archivePath}\" -C \"{_baseDir}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            });

            if (tarProcess != null)
            {
                await tarProcess.WaitForExitAsync();
                if (tarProcess.ExitCode != 0)
                {
                    var stderr = await tarProcess.StandardError.ReadToEndAsync();
                    throw new Exception($"Extraction failed: {stderr}");
                }
            }

            progress?.Report(("Cleaning up...", 0.98));
            File.Delete(archivePath);

            progress?.Report(("Download complete!", 1.0));

            if (!IsModelDownloaded)
            {
                throw new Exception("Download completed but model files are missing.");
            }

            // Reset so next synthesis will initialize the engine
            _initFailed = false;
        }
        catch
        {
            // Clean up partial download
            try { if (File.Exists(archivePath)) File.Delete(archivePath); } catch { }
            throw;
        }
    }

    public void Dispose()
    {
        _tts?.Dispose();
        _tts = null;
    }
}
