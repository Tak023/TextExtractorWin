using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using TextExtractorWin.Services;

namespace TextExtractorWin.Views;

public sealed partial class SpeechSettingsPage : Page
{
    private bool _isLoading;

    public SpeechSettingsPage()
    {
        this.InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        _isLoading = true;
        try
        {
            // Windows SAPI voices
            var voices = App.SpeechService.AvailableVoices;
            var voiceItems = voices
                .Select(v => new VoiceItem(v.VoiceInfo.Name, v.VoiceInfo.Name, false))
                .ToList();

            // Kokoro voices
            foreach (var kv in KokoroService.Voices)
            {
                voiceItems.Add(new VoiceItem($"{kv.DisplayName} \u2014 Kokoro", kv.Id, true));
            }

            VoiceComboBox.ItemsSource = voiceItems;

            // Select current voice
            var currentVoice = App.Settings.PreferredVoice;
            if (!string.IsNullOrEmpty(currentVoice))
            {
                var selectedItem = voiceItems.FirstOrDefault(v => v.VoiceId == currentVoice);
                if (selectedItem != null)
                {
                    VoiceComboBox.SelectedItem = selectedItem;
                }
            }

            if (VoiceComboBox.SelectedItem == null && voiceItems.Count > 0)
            {
                VoiceComboBox.SelectedIndex = 0;
            }

            // Load speech rate
            SpeechRateSlider.Value = App.Settings.SpeechRate;
            UpdateSpeechRateText();

            UpdateKokoroDownloadPanel();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void UpdateSpeechRateText()
    {
        SpeechRateText.Text = $"{SpeechRateSlider.Value:F1}x";
    }

    private void UpdateKokoroDownloadPanel()
    {
        if (VoiceComboBox.SelectedItem is VoiceItem item && item.IsKokoro)
        {
            KokoroDownloadPanel.Visibility = App.SpeechService.Kokoro.IsModelDownloaded
                ? Visibility.Collapsed
                : Visibility.Visible;
        }
        else
        {
            KokoroDownloadPanel.Visibility = Visibility.Collapsed;
        }
    }

    private async void VoiceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateKokoroDownloadPanel();

        if (_isLoading) return;
        if (VoiceComboBox.SelectedItem is VoiceItem item)
        {
            App.Settings.PreferredVoice = item.VoiceId;
            await App.Settings.SaveAsync();
        }
    }

    private async void SpeechRateSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_isLoading) return;
        UpdateSpeechRateText();
        App.Settings.SpeechRate = e.NewValue;
        await App.Settings.SaveAsync();
    }

    private void TestButton_Click(object sender, RoutedEventArgs e)
    {
        const string testText = "Hello! This is a test of the text-to-speech feature in TextExtractor.";
        var voiceId = (VoiceComboBox.SelectedItem as VoiceItem)?.VoiceId;
        App.SpeechService.Speak(testText, SpeechRateSlider.Value, voiceId);
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        App.SpeechService.Stop();
    }

    private async void DownloadKokoroButton_Click(object sender, RoutedEventArgs e)
    {
        DownloadKokoroButton.IsEnabled = false;
        DownloadSpinner.Visibility = Visibility.Visible;
        DownloadSpinner.IsActive = true;
        DownloadProgressBar.Visibility = Visibility.Visible;
        DownloadStatusText.Text = "Starting download...";

        var progress = new Progress<(string Status, double Progress)>(update =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                DownloadStatusText.Text = update.Status;
                DownloadProgressBar.Value = update.Progress;
            });
        });

        try
        {
            await App.SpeechService.Kokoro.DownloadModelAsync(progress);

            DownloadStatusText.Text = "Kokoro voices installed! Click 'Test Voice' to try them.";
            KokoroInfoBar.Severity = InfoBarSeverity.Success;
            KokoroInfoBar.Title = "Download complete";
            KokoroInfoBar.Message = "Kokoro voices are ready to use.";

            await Task.Delay(2000);
            UpdateKokoroDownloadPanel();
        }
        catch (Exception ex)
        {
            DownloadStatusText.Text = $"Download failed: {ex.Message}";
            KokoroInfoBar.Severity = InfoBarSeverity.Error;
            KokoroInfoBar.Title = "Download failed";
            KokoroInfoBar.Message = ex.Message;
            DownloadKokoroButton.IsEnabled = true;
        }
        finally
        {
            DownloadSpinner.IsActive = false;
            DownloadSpinner.Visibility = Visibility.Collapsed;
            DownloadProgressBar.Visibility = Visibility.Collapsed;
        }
    }

    private record VoiceItem(string DisplayName, string VoiceId, bool IsKokoro)
    {
        public override string ToString() => DisplayName;
    }
}
