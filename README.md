# TextExtractor for Windows

A modern OCR text extraction tool for Windows 11, built with WinUI 3 and the Windows App SDK.

## Features

- **Quick Screen Capture**: Select any region of your screen to extract text using OCR
- **Global Hotkeys**: Works even when minimized to the system tray
  - `Ctrl+Shift+1` - Capture text with line breaks preserved
  - `Ctrl+Shift+2` - Capture text as a single line
  - `Ctrl+Shift+3` - Capture text and read it aloud
- **Text-to-Speech**: Reads captured text aloud with customizable voice and speed
- **Multi-Language Support**: Supports all Windows OCR languages
- **Capture History**: Access previously captured text easily
- **Additive Clipboard**: Optionally append captured text to existing clipboard content
- **System Tray**: Runs quietly in the background with right-click context menu

## Requirements

- Windows 10 version 1809 (build 17763) or later (Windows 11 recommended)
- .NET 8.0 Runtime (included in self-contained builds)
- Windows 10 SDK (10.0.26100.0) — only required when building from source

## Installation

### From a Release Build

1. Download and extract the release archive
2. Create desktop and Start Menu shortcuts using **one** of the following:
   ```powershell
   powershell -ExecutionPolicy Bypass -File CreateShortcut.ps1
   ```
   Or double-click `CreateShortcut.vbs`
3. Launch TextExtractor from the shortcut
4. The app minimizes to the system tray — look for its icon there

### Auto-Start with Windows

Open **Settings > General** in the app and toggle **Start with Windows**. This creates a shortcut in your Startup folder automatically.

## Building from Source

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10 SDK (10.0.26100.0)
- Visual Studio 2022 (recommended) or VS Code with the C# extension

### Build Steps

1. Clone the repository:
   ```bash
   git clone <repo-url>
   cd TextExtractorWin
   ```

2. Build using the provided script:
   ```batch
   build.bat
   ```
   This restores packages, builds Release x64, and publishes a self-contained application.

3. Or build manually:
   ```batch
   dotnet restore
   dotnet build -c Release -p:Platform=x64
   dotnet publish -c Release -r win-x64 --self-contained true
   ```

4. Create a distribution folder (copies build output to `dist/`):
   ```powershell
   powershell -ExecutionPolicy Bypass -File CreateDist.ps1
   ```

5. Create desktop and Start Menu shortcuts:
   ```powershell
   powershell -ExecutionPolicy Bypass -File CreateShortcut.ps1
   ```
   You can also specify a custom exe path:
   ```powershell
   .\CreateShortcut.ps1 -ExePath "C:\path\to\TextExtractorWin.exe"
   ```

## Usage

1. Press `Ctrl+Shift+1` (or other hotkey) to start capture
2. Click and drag to select the screen region containing text
3. Release to capture — text is automatically copied to clipboard
4. A notification confirms the capture with word/character count

### Settings

Double-click the tray icon to open settings:

- **General**: Startup options, sound/notification preferences, clipboard mode, history size
- **Shortcuts**: View current keyboard shortcuts
- **Languages**: Select OCR language
- **Speech**: Configure text-to-speech voice and speed
- **History**: View and re-copy previous captures
- **About**: App info and feature reference

## Technology Stack

- **UI Framework**: WinUI 3 with Windows App SDK 1.6
- **OCR Engine**: Windows.Media.Ocr (built-in Windows OCR)
- **Text-to-Speech**: System.Speech (SpeechSynthesizer)
- **System Tray**: Windows Forms NotifyIcon on a dedicated STA thread
- **Global Hotkeys**: Win32 RegisterHotKey via P/Invoke

## Project Structure

```
TextExtractorWin/
├── Assets/             # App icon and resources
├── Helpers/            # Native methods (P/Invoke), screen capture utilities
├── Models/             # Data models (CaptureMode, CaptureResult)
├── Services/           # Core services (OCR, Hotkey, Speech, Clipboard, Settings, etc.)
├── Views/              # UI pages, main window, and selection overlay
├── Program.cs          # Custom entry point (DispatcherQueue bootstrap)
├── App.xaml            # Application lifecycle and service initialization
├── build.bat           # Build and publish script
├── CreateDist.ps1      # Creates a dist/ folder from the build output
├── CreateShortcut.ps1  # PowerShell shortcut creation (Desktop + Start Menu)
└── CreateShortcut.vbs  # VBScript shortcut creation (alternative)
```

## License

MIT License

## Credits

- Built with [Windows App SDK](https://github.com/microsoft/WindowsAppSDK)
