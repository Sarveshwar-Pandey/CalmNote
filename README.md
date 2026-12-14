# CalmNote

## 1. Description

CalmNote is a lightweight desktop application for Windows 11. The application opens as an always-on-top window over other open windows. It uses native C#, Windows Presentation Foundation (WPF), and the Windows Multimedia API (`winmm.dll`). The compiled executable (`CalmNote.exe`) is 112 KB and does not require external libraries.

The application provides two main functions:
- Note management with separate sections for text notes and voice notes.
- Clock reminders with a large-font pop-up alert when the set time ends.

## 2. System Requirements

- Operating system: Windows 11 (64-bit)
- Runtime: .NET Framework 4.8 (included with Windows 11)
- Audio input: Standard Windows microphone for voice notes

## 3. Features

### 3.1 Always-on-Top Window and System Tray

- The main window stays above other windows by default. Click **Pinned** in the top bar to turn this mode on or off.
- Press `Ctrl + Shift + Space` from any screen to show or hide the window.
- Click the close button to hide the window to the Windows system tray. Active reminders continue to run in the background.
- Click the theme icon in the top bar to switch between light mode and dark mode.

### 3.2 Text Notes

- Click **Text Notes** on the Notes home screen to open the text section.
- Create, rename, and delete subfolders in the left sidebar.
- Write notes in the editor and filter saved notes with the search box.
- Click **Save** or press `Ctrl + S` to save a new note. The save dialog shows the current date and time as the default name. All text in the name box is selected automatically. Start typing to replace the default name, or press `Enter` to keep it.

### 3.3 Voice Notes

- Click **Voice Notes** on the Notes home screen to open the voice section.
- Create, rename, and delete voice subfolders independently from text subfolders.
- Select a microphone from the input list.
- Click **Record** to start 44.1 kHz, 16-bit PCM WAV audio capture.
- Click **Pause** to pause the recording, and click **Resume** to continue the same recording.
- Monitor the 20-bar level meter to confirm microphone input.
- Click **Save Recording** to open the save dialog with the pre-selected default date and time.
- Play, pause, seek, rename, or delete saved `.wav` files in the built-in player.

### 3.4 Clock Reminders

- Click **Reminders** in the top navigation bar to open the reminder section.
- View the current time and date on the digital clock header.
- Enter a task description.
- Select **Countdown** mode to set a duration with preset buttons or custom hours, minutes, and seconds.
- Select **Clock Time** mode to set a specific time and date.
- Click **Set Reminder** to activate the reminder.
- When the set time ends, a centered pop-up window opens above all screens. The window shows the task in a large font, displays the overdue duration, and plays a chime if enabled.
- Click **Done / Dismiss** to complete the reminder, or click **Snooze 5 min** or **Snooze 10 min** to delay it.

## 4. Usage

### 4.1 Run the Application

1. Open the project folder.
2. Double-click `CalmNote.exe`.

### 4.2 Build from Source

Use the included PowerShell script to compile `CalmNote.exe` with the built-in Windows .NET compiler (`csc.exe`):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## 5. Project Structure

```text
CalmNote/
├── CalmNote.exe                 Standalone Windows executable
├── build.ps1                    Build script using Windows csc.exe
├── README.md                    Application documentation
└── src/
    ├── Program.cs               Application entry point and single-instance lock
    ├── app.manifest             Windows 11 PerMonitorV2 DPI manifest
    ├── Models/
    │   └── AppModels.cs         Data models for folders, notes, reminders, and settings
    ├── Services/
    │   ├── NativeInterop.cs     DWM rounded corners, global hotkey, and chime generator
    │   ├── ReminderService.cs   Background reminder timer and state manager
    │   ├── StorageService.cs    Local file system and JSON persistence
    │   └── WaveRecorderService.cs Native WinMM audio capture service
    └── UI/
        ├── MainWindow.cs        Main pop-up shell, navigation, and system tray
        ├── NotesHomeView.cs     Notes landing screen with Text and Voice cards
        ├── ReminderAlertWindow.cs Large-font overdue reminder pop-up window
        ├── RemindersView.cs     Clock reminder interface
        ├── SaveNameDialog.cs    File and folder naming dialog
        ├── TextNotesView.cs     Text subfolders, note list, and editor
        ├── ThemeManager.cs      Light and dark color palettes and UI helpers
        └── VoiceNotesView.cs    Voice subfolders, recorder, and audio player
```

## 6. Local Data Location

The application stores user files in `%LOCALAPPDATA%\CalmNote\`:

- `TextNotes\` contains text note subfolders and `.txt` files.
- `VoiceNotes\` contains voice note subfolders and `.wav` files.
- `reminders.json` stores active and completed reminders.
- `settings.json` stores theme, pin state, and window size.
