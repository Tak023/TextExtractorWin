using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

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
            var voices = App.SpeechService.AvailableVoices;
            var voiceNames = voices.Select(v => v.VoiceInfo.Name).ToList();

            VoiceComboBox.ItemsSource = voiceNames;

            // Select current voice
            var currentVoice = App.Settings.PreferredVoice;
            if (!string.IsNullOrEmpty(currentVoice) && voiceNames.Contains(currentVoice))
            {
                VoiceComboBox.SelectedItem = currentVoice;
            }

            if (VoiceComboBox.SelectedItem == null && voiceNames.Count > 0)
            {
                VoiceComboBox.SelectedIndex = 0;
            }

            // Load speech rate
            SpeechRateSlider.Value = App.Settings.SpeechRate;
            UpdateSpeechRateText();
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

    private async void VoiceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading) return;
        if (VoiceComboBox.SelectedItem is string voiceName)
        {
            App.Settings.PreferredVoice = voiceName;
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
        var voiceName = VoiceComboBox.SelectedItem as string;
        App.SpeechService.Speak(testText, SpeechRateSlider.Value, voiceName);
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        App.SpeechService.Stop();
    }
}
