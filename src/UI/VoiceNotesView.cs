using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using CalmNote.Models;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// Dedicated Voice Notes section with separate renameable subfolders,
    /// native WinMM WAV recorder with Pause/Resume & live voice level meter,
    /// pre-selected default-date Save dialog, and built-in audio player.
    /// </summary>
    public class VoiceNotesView : UserControl, IDisposable
    {
        private readonly StorageService _storage;
        private readonly WaveRecorderService _recorder;
        private readonly Action _onBack;
        private readonly Func<Window> _getOwnerWindow;
        private ThemePalette _theme;

        private string _selectedFolder;
        private List<AudioInputDevice> _devices;
        private int _selectedDeviceId = -1;

        private StackPanel _foldersPanel;
        private StackPanel _recordingsPanel;
        private ComboBox _micCombo;
        private TextBlock _timerText;
        private TextBlock _statusBadgeText;
        private Border _statusBadge;
        private Rectangle[] _meterBars;
        private Button _recordBtn;
        private Button _pauseBtn;
        private Button _saveBtn;
        private Button _discardBtn;

        private readonly DispatcherTimer _uiTimer;
        private double _latestLevel;

        // Built-in audio player
        private readonly MediaPlayer _player = new MediaPlayer();
        private string _playingFilePath;
        private bool _isPlayingAudio;
        private bool _isDraggingSlider;
        private Border _playerBar;
        private TextBlock _playerTitle;
        private TextBlock _playerTime;
        private Button _playerToggleBtn;
        private Slider _playerSlider;

        public VoiceNotesView(StorageService storage, ThemePalette theme, Action onBack, Func<Window> getOwnerWindow)
        {
            _storage = storage;
            _theme = theme;
            _onBack = onBack;
            _getOwnerWindow = getOwnerWindow;
            _recorder = new WaveRecorderService();
            _recorder.LevelChanged += lvl => _latestLevel = lvl;

            _devices = WaveRecorderService.GetInputDevices();
            if (_devices.Count > 0) _selectedDeviceId = _devices[0].DeviceId;

            var folders = _storage.GetFolders(true);
            _selectedFolder = folders.Count > 0 ? folders[0].Name : "General";

            _player.MediaEnded += (s, e) =>
            {
                _isPlayingAudio = false;
                _player.Position = TimeSpan.Zero;
                _player.Pause();
                UpdatePlayerUi();
            };

            _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(75) };
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            BuildUi();
            RefreshFoldersAndRecordings();
            UpdateRecorderControls();
        }

        public void ApplyTheme(ThemePalette theme)
        {
            _theme = theme;
            BuildUi();
            RefreshFoldersAndRecordings();
            UpdateRecorderControls();
            UpdatePlayerUi();
        }

        private void BuildUi()
        {
            var root = new Grid { Background = _theme.Canvas };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(178) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // --- Column 0: Voice Subfolders Sidebar ---
            var sidebar = new DockPanel
            {
                Background = _theme.Sidebar,
                LastChildFill = true
            };

            var backRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(10, 12, 10, 10),
                Cursor = Cursors.Hand
            };
            backRow.Children.Add(UiFactory.CreateIcon(UiFactory.IconBack, 15, _theme.TextSecondary, 1.9));
            backRow.Children.Add(new TextBlock
            {
                Text = "Notes",
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            backRow.MouseLeftButtonUp += (s, e) => { if (_onBack != null) _onBack(); };
            DockPanel.SetDock(backRow, Dock.Top);
            sidebar.Children.Add(backRow);

            var folderHeader = new DockPanel { Margin = new Thickness(12, 4, 8, 6) };
            var addFolderBtn = UiFactory.CreateIconButton(UiFactory.IconPlus, 14, _theme.TextSecondary, _theme.Hover, "New Voice Subfolder", 24);
            addFolderBtn.Click += (s, e) => OnCreateFolder();
            DockPanel.SetDock(addFolderBtn, Dock.Right);
            folderHeader.Children.Add(addFolderBtn);
            folderHeader.Children.Add(new TextBlock
            {
                Text = "VOICE FOLDERS",
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(folderHeader, Dock.Top);
            sidebar.Children.Add(folderHeader);

            _foldersPanel = new StackPanel { Margin = new Thickness(6, 2, 6, 10) };
            sidebar.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _foldersPanel
            });

            Grid.SetColumn(sidebar, 0);
            root.Children.Add(sidebar);

            // Divider
            var div = new Border { Background = _theme.Border };
            Grid.SetColumn(div, 1);
            root.Children.Add(div);

            // --- Column 2: Recorder Card + Recordings List + Player Bar ---
            var mainDock = new DockPanel { Background = _theme.Canvas, LastChildFill = true };

            // Top: Voice Recorder Card
            var recorderCard = BuildRecorderCard();
            DockPanel.SetDock(recorderCard, Dock.Top);
            mainDock.Children.Add(recorderCard);

            // Bottom: Built-in Audio Player Bar (hidden until a recording is played)
            _playerBar = BuildPlayerBar();
            _playerBar.Visibility = string.IsNullOrEmpty(_playingFilePath) ? Visibility.Collapsed : Visibility.Visible;
            DockPanel.SetDock(_playerBar, Dock.Bottom);
            mainDock.Children.Add(_playerBar);

            // Center: Saved Recordings List
            var listDock = new DockPanel { Margin = new Thickness(18, 6, 18, 10), LastChildFill = true };
            var listHeader = new TextBlock
            {
                Text = "SAVED RECORDINGS",
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextMuted,
                Margin = new Thickness(2, 6, 0, 8)
            };
            DockPanel.SetDock(listHeader, Dock.Top);
            listDock.Children.Add(listHeader);

            _recordingsPanel = new StackPanel();
            listDock.Children.Add(new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _recordingsPanel
            });
            mainDock.Children.Add(listDock);

            Grid.SetColumn(mainDock, 2);
            root.Children.Add(mainDock);

            Content = root;
        }

        private Border BuildRecorderCard()
        {
            var card = new Border
            {
                Background = _theme.Card,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 16),
                Margin = new Thickness(18, 14, 18, 6)
            };

            var stack = new StackPanel();

            // Row 1: Status pill + Mic selector
            var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };

            _statusBadge = new Border
            {
                Background = _theme.Sidebar,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 4, 10, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            _statusBadgeText = new TextBlock
            {
                Text = "Ready",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextSecondary
            };
            _statusBadge.Child = _statusBadgeText;
            DockPanel.SetDock(_statusBadge, Dock.Left);
            topRow.Children.Add(_statusBadge);

            var micPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var micIcon = UiFactory.CreateIcon(UiFactory.IconMic, 13, _theme.TextMuted, 1.7);
            micIcon.Margin = new Thickness(0, 0, 6, 0);
            micPanel.Children.Add(micIcon);

            _micCombo = new ComboBox
            {
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                Width = 190,
                Height = 26,
                ItemsSource = _devices
            };
            var sel = _devices.FirstOrDefault(d => d.DeviceId == _selectedDeviceId) ?? _devices.FirstOrDefault();
            _micCombo.SelectedItem = sel;
            _micCombo.SelectionChanged += (s, e) =>
            {
                var dev = _micCombo.SelectedItem as AudioInputDevice;
                if (dev != null) _selectedDeviceId = dev.DeviceId;
            };
            micPanel.Children.Add(_micCombo);
            topRow.Children.Add(micPanel);
            stack.Children.Add(topRow);

            // Row 2: Timer + Live 16-bar Voice Level Meter
            var meterRow = new DockPanel { Margin = new Thickness(0, 2, 0, 14) };

            _timerText = new TextBlock
            {
                Text = "00:00.0",
                FontFamily = new FontFamily("Consolas, Segoe UI Variable Text, Segoe UI"),
                FontSize = 26,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Width = 118
            };
            DockPanel.SetDock(_timerText, Dock.Left);
            meterRow.Children.Add(_timerText);

            var meterContainer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Height = 34
            };
            _meterBars = new Rectangle[20];
            for (int i = 0; i < _meterBars.Length; i++)
            {
                var bar = new Rectangle
                {
                    Width = 5,
                    Height = 6,
                    RadiusX = 2.5,
                    RadiusY = 2.5,
                    Fill = _theme.Border,
                    Margin = new Thickness(2.5, 0, 2.5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                _meterBars[i] = bar;
                meterContainer.Children.Add(bar);
            }
            meterRow.Children.Add(meterContainer);
            stack.Children.Add(meterRow);

            // Row 3: Record / Pause-Resume / Save / Discard buttons
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal };

            _recordBtn = UiFactory.CreatePillButton(
                "●  Record",
                _theme.AccentTerra,
                Brushes.White,
                _theme.AccentTerra,
                new Thickness(16, 8, 16, 8),
                12.5,
                8);
            _recordBtn.Margin = new Thickness(0, 0, 8, 0);
            _recordBtn.Click += (s, e) => OnStartRecord();

            _pauseBtn = UiFactory.CreatePillButton(
                "Pause",
                _theme.AccentAmberSoft,
                _theme.AccentAmber,
                _theme.Hover,
                new Thickness(16, 8, 16, 8),
                12.5,
                8,
                _theme.Border);
            _pauseBtn.Margin = new Thickness(0, 0, 8, 0);
            _pauseBtn.Click += (s, e) => OnTogglePause();

            _saveBtn = UiFactory.CreatePillButton(
                "Save Recording",
                _theme.AccentSage,
                Brushes.White,
                _theme.AccentSage,
                new Thickness(16, 8, 16, 8),
                12.5,
                8);
            _saveBtn.Margin = new Thickness(0, 0, 8, 0);
            _saveBtn.Click += (s, e) => OnSaveRecording();

            _discardBtn = UiFactory.CreatePillButton(
                "Discard",
                _theme.Sidebar,
                _theme.TextSecondary,
                _theme.Hover,
                new Thickness(12, 8, 12, 8),
                12,
                8,
                _theme.Border);
            _discardBtn.Click += (s, e) => OnDiscardRecording();

            btnRow.Children.Add(_recordBtn);
            btnRow.Children.Add(_pauseBtn);
            btnRow.Children.Add(_saveBtn);
            btnRow.Children.Add(_discardBtn);
            stack.Children.Add(btnRow);

            card.Child = stack;
            return card;
        }

        private Border BuildPlayerBar()
        {
            var bar = new Border
            {
                Background = _theme.Sidebar,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 10, 16, 10)
            };

            var dock = new DockPanel();

            _playerToggleBtn = UiFactory.CreateIconButton(UiFactory.IconPlay, 15, _theme.AccentSage, _theme.Hover, "Play / Pause", 32, true);
            _playerToggleBtn.Margin = new Thickness(0, 0, 10, 0);
            _playerToggleBtn.Click += (s, e) => TogglePlayPause();
            DockPanel.SetDock(_playerToggleBtn, Dock.Left);
            dock.Children.Add(_playerToggleBtn);

            _playerTime = new TextBlock
            {
                Text = "00:00 / 00:00",
                FontFamily = new FontFamily("Consolas, Segoe UI"),
                FontSize = 11.5,
                Foreground = _theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            DockPanel.SetDock(_playerTime, Dock.Right);
            dock.Children.Add(_playerTime);

            var centerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _playerTitle = new TextBlock
            {
                Text = "",
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _playerSlider = new Slider
            {
                Minimum = 0,
                Maximum = 1,
                Value = 0,
                Margin = new Thickness(0, 2, 0, 0),
                IsMoveToPointEnabled = true
            };
            _playerSlider.PreviewMouseDown += (s, e) => _isDraggingSlider = true;
            _playerSlider.PreviewMouseUp += (s, e) =>
            {
                _isDraggingSlider = false;
                if (_player.NaturalDuration.HasTimeSpan)
                {
                    _player.Position = TimeSpan.FromSeconds(_playerSlider.Value * _player.NaturalDuration.TimeSpan.TotalSeconds);
                }
            };
            centerStack.Children.Add(_playerTitle);
            centerStack.Children.Add(_playerSlider);
            dock.Children.Add(centerStack);

            bar.Child = dock;
            return bar;
        }

        private void OnStartRecord()
        {
            try
            {
                StopAudioPlayback();
                _recorder.Start(_selectedDeviceId);
                UpdateRecorderControls();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Microphone Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnTogglePause()
        {
            if (!_recorder.IsRecording) return;
            if (_recorder.IsPaused)
                _recorder.Resume();
            else
                _recorder.Pause();
            UpdateRecorderControls();
        }

        private void OnDiscardRecording()
        {
            _recorder.Discard();
            _latestLevel = 0;
            UpdateRecorderControls();
        }

        private void OnSaveRecording()
        {
            if (!_recorder.IsRecording && !_recorder.HasRecordedAudio) return;

            // Pause while user enters the file name so they don't record background noise
            // and don't lose the take if they cancel the dialog!
            if (_recorder.IsRecording && !_recorder.IsPaused)
            {
                _recorder.Pause();
                UpdateRecorderControls();
            }

            var folders = _storage.GetFolders(true).Select(f => f.Name).ToList();
            string defaultDateName = StorageService.DefaultDateTitle();

            var dlg = new SaveNameDialog(
                _theme,
                "Save Voice Note",
                "Start typing to replace the default date name, or press Enter to keep it.",
                defaultDateName,
                "Save Audio",
                folders,
                _selectedFolder);
            dlg.Owner = _getOwnerWindow();

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string chosenFolder = string.IsNullOrEmpty(dlg.SelectedFolder) ? _selectedFolder : dlg.SelectedFolder;
                    string chosenName = string.IsNullOrWhiteSpace(dlg.EnteredName) ? defaultDateName : dlg.EnteredName;

                    string wavPath = _storage.GetUniqueVoiceFilePath(chosenFolder, chosenName);
                    _recorder.SaveToWav(wavPath);
                    _selectedFolder = chosenFolder;
                    _latestLevel = 0;
                    UpdateRecorderControls();
                    RefreshFoldersAndRecordings();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not save recording: " + ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void UpdateRecorderControls()
        {
            if (_recordBtn == null) return;

            bool recording = _recorder.IsRecording;
            bool paused = _recorder.IsPaused;
            bool hasAudio = _recorder.HasRecordedAudio;

            _recordBtn.IsEnabled = !recording;
            _micCombo.IsEnabled = !recording;
            _pauseBtn.IsEnabled = recording;
            _pauseBtn.Content = paused ? "Resume" : "Pause";
            _saveBtn.IsEnabled = recording || hasAudio;
            _discardBtn.IsEnabled = recording || hasAudio;

            if (recording && !paused)
            {
                _statusBadge.Background = _theme.AccentTerraSoft;
                _statusBadgeText.Foreground = _theme.AccentTerra;
                _statusBadgeText.Text = "● Recording";
            }
            else if (recording && paused)
            {
                _statusBadge.Background = _theme.AccentAmberSoft;
                _statusBadgeText.Foreground = _theme.AccentAmber;
                _statusBadgeText.Text = "❚❚ Paused";
            }
            else
            {
                _statusBadge.Background = _theme.Sidebar;
                _statusBadgeText.Foreground = _theme.TextSecondary;
                _statusBadgeText.Text = "Ready";
                _timerText.Text = "00:00.0";
            }
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            if (_recorder.IsRecording)
            {
                TimeSpan el = _recorder.Elapsed;
                _timerText.Text = string.Format("{0:00}:{1:00}.{2}", (int)el.TotalMinutes, el.Seconds, el.Milliseconds / 100);
            }

            // Update 20-bar audio level meter
            if (_meterBars != null)
            {
                double lvl = (_recorder.IsRecording && !_recorder.IsPaused) ? _latestLevel : 0.0;
                int activeCount = (int)Math.Round(lvl * _meterBars.Length);
                for (int i = 0; i < _meterBars.Length; i++)
                {
                    if (i < activeCount)
                    {
                        double ratio = (double)(i + 1) / _meterBars.Length;
                        _meterBars[i].Height = 8 + ratio * 24;
                        _meterBars[i].Fill = i > 15 ? _theme.AccentTerra : _theme.AccentSage;
                    }
                    else
                    {
                        _meterBars[i].Height = 6;
                        _meterBars[i].Fill = _theme.Border;
                    }
                }
            }

            // Update audio player progress
            if (_isPlayingAudio && !_isDraggingSlider && _player.NaturalDuration.HasTimeSpan)
            {
                TimeSpan pos = _player.Position;
                TimeSpan dur = _player.NaturalDuration.TimeSpan;
                if (dur.TotalSeconds > 0)
                {
                    _playerSlider.Value = Math.Min(1.0, pos.TotalSeconds / dur.TotalSeconds);
                    _playerTime.Text = string.Format("{0:mm\\:ss} / {1:mm\\:ss}", pos, dur);
                }
            }
        }

        private void RefreshFoldersAndRecordings()
        {
            var folders = _storage.GetFolders(true);
            if (!folders.Any(f => string.Equals(f.Name, _selectedFolder, StringComparison.OrdinalIgnoreCase)))
            {
                _selectedFolder = folders.Count > 0 ? folders[0].Name : "General";
            }

            _foldersPanel.Children.Clear();
            foreach (var folder in folders)
            {
                bool isSelected = string.Equals(folder.Name, _selectedFolder, StringComparison.OrdinalIgnoreCase);
                _foldersPanel.Children.Add(CreateFolderRow(folder, isSelected));
            }

            _recordingsPanel.Children.Clear();
            var items = _storage.GetVoiceNotes(_selectedFolder);
            if (items.Count == 0)
            {
                _recordingsPanel.Children.Add(new TextBlock
                {
                    Text = "No voice recordings in \"" + _selectedFolder + "\" yet.\nPress Record above to capture your voice.",
                    FontFamily = UiFactory.AppFont,
                    FontSize = 12.5,
                    Foreground = _theme.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 14, 4, 8)
                });
                return;
            }

            foreach (var item in items)
            {
                _recordingsPanel.Children.Add(CreateRecordingRow(item));
            }
        }

        private Border CreateFolderRow(NoteFolder folder, bool isSelected)
        {
            var row = new Border
            {
                Background = isSelected ? _theme.Selected : Brushes.Transparent,
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 6, 6),
                Margin = new Thickness(0, 1, 0, 1),
                Cursor = Cursors.Hand
            };

            var dock = new DockPanel();

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed };
            var renBtn = UiFactory.CreateIconButton(UiFactory.IconEdit, 12, _theme.TextSecondary, _theme.Hover, "Rename folder", 22);
            renBtn.Click += (s, e) => { e.Handled = true; OnRenameFolder(folder.Name); };
            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 12, _theme.AccentTerra, _theme.AccentTerraSoft, "Delete folder", 22);
            delBtn.Click += (s, e) => { e.Handled = true; OnDeleteFolder(folder.Name); };
            actions.Children.Add(renBtn);
            actions.Children.Add(delBtn);
            DockPanel.SetDock(actions, Dock.Right);
            dock.Children.Add(actions);

            var countText = new TextBlock
            {
                Text = folder.ItemCount.ToString(),
                FontFamily = UiFactory.AppFont,
                FontSize = 11,
                Foreground = _theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            DockPanel.SetDock(countText, Dock.Right);
            dock.Children.Add(countText);

            var icon = UiFactory.CreateIcon(UiFactory.IconFolder, 14, isSelected ? _theme.AccentSage : _theme.TextSecondary, 1.7);
            icon.Margin = new Thickness(0, 0, 7, 0);
            DockPanel.SetDock(icon, Dock.Left);
            dock.Children.Add(icon);

            dock.Children.Add(new TextBlock
            {
                Text = folder.Name,
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                FontWeight = isSelected ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = _theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            row.Child = dock;

            row.MouseEnter += (s, e) =>
            {
                if (!isSelected) row.Background = _theme.Hover;
                actions.Visibility = Visibility.Visible;
                countText.Visibility = Visibility.Collapsed;
            };
            row.MouseLeave += (s, e) =>
            {
                if (!isSelected) row.Background = Brushes.Transparent;
                actions.Visibility = Visibility.Collapsed;
                countText.Visibility = Visibility.Visible;
            };
            row.MouseLeftButtonUp += (s, e) =>
            {
                _selectedFolder = folder.Name;
                RefreshFoldersAndRecordings();
            };

            return row;
        }

        private Border CreateRecordingRow(VoiceNoteItem item)
        {
            bool isThisPlaying = string.Equals(_playingFilePath, item.FilePath, StringComparison.OrdinalIgnoreCase);

            var row = new Border
            {
                Background = isThisPlaying ? _theme.AccentSageSoft : _theme.Card,
                BorderBrush = isThisPlaying ? _theme.AccentSage : _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 9, 10, 9),
                Margin = new Thickness(0, 0, 0, 7)
            };

            var dock = new DockPanel();

            var playBtn = UiFactory.CreateIconButton(
                (isThisPlaying && _isPlayingAudio) ? UiFactory.IconPause : UiFactory.IconPlay,
                14,
                _theme.AccentSage,
                _theme.Hover,
                "Play recording",
                32,
                true);
            playBtn.Margin = new Thickness(0, 0, 10, 0);
            playBtn.Click += (s, e) => PlayVoiceNote(item);
            DockPanel.SetDock(playBtn, Dock.Left);
            dock.Children.Add(playBtn);

            var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var renBtn = UiFactory.CreateIconButton(UiFactory.IconEdit, 13, _theme.TextSecondary, _theme.Hover, "Rename", 26);
            renBtn.Click += (s, e) => OnRenameRecording(item);
            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 13, _theme.AccentTerra, _theme.AccentTerraSoft, "Delete", 26);
            delBtn.Click += (s, e) => OnDeleteRecording(item);
            rightActions.Children.Add(renBtn);
            rightActions.Children.Add(delBtn);
            DockPanel.SetDock(rightActions, Dock.Right);
            dock.Children.Add(rightActions);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = item.Title,
                FontFamily = UiFactory.AppFont,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            info.Children.Add(new TextBlock
            {
                Text = string.Format("{0}  •  {1}  •  {2}", item.DurationText, item.SizeText, item.CreatedAt.ToString("MMM dd, hh:mm tt")),
                FontFamily = UiFactory.AppFont,
                FontSize = 11,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            });
            dock.Children.Add(info);

            row.Child = dock;
            return row;
        }

        private void PlayVoiceNote(VoiceNoteItem item)
        {
            if (string.Equals(_playingFilePath, item.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                TogglePlayPause();
                return;
            }

            try
            {
                _player.Close();
                _player.Open(new Uri(item.FilePath, UriKind.Absolute));
                _player.Play();
                _playingFilePath = item.FilePath;
                _isPlayingAudio = true;
                _playerTitle.Text = item.Title;
                _playerTime.Text = "00:00 / " + item.DurationText;
                _playerSlider.Value = 0;
                _playerBar.Visibility = Visibility.Visible;
                UpdatePlayerUi();
                RefreshFoldersAndRecordings();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to play audio: " + ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void TogglePlayPause()
        {
            if (string.IsNullOrEmpty(_playingFilePath)) return;
            if (_isPlayingAudio)
            {
                _player.Pause();
                _isPlayingAudio = false;
            }
            else
            {
                _player.Play();
                _isPlayingAudio = true;
            }
            UpdatePlayerUi();
            RefreshFoldersAndRecordings();
        }

        private void UpdatePlayerUi()
        {
            if (_playerToggleBtn == null) return;
            _playerToggleBtn.Content = UiFactory.CreateIcon(
                _isPlayingAudio ? UiFactory.IconPause : UiFactory.IconPlay,
                15,
                _theme.AccentSage,
                1.7,
                true);
        }

        private void StopAudioPlayback()
        {
            try
            {
                _player.Stop();
                _player.Close();
            }
            catch { }
            _isPlayingAudio = false;
            _playingFilePath = null;
            if (_playerBar != null) _playerBar.Visibility = Visibility.Collapsed;
        }

        private void OnCreateFolder()
        {
            var dlg = new SaveNameDialog(_theme, "New Voice Folder", "Create a subfolder to organize your voice recordings.", "New Folder", "Create");
            dlg.Owner = _getOwnerWindow();
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                try
                {
                    var created = _storage.CreateFolder(true, dlg.EnteredName);
                    _selectedFolder = created.Name;
                    RefreshFoldersAndRecordings();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void OnRenameFolder(string oldName)
        {
            StopAudioPlayback();
            var dlg = new SaveNameDialog(_theme, "Rename Voice Folder", "Enter a new name for \"" + oldName + "\".", oldName, "Rename");
            dlg.Owner = _getOwnerWindow();
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                try
                {
                    var renamed = _storage.RenameFolder(true, oldName, dlg.EnteredName);
                    if (string.Equals(_selectedFolder, oldName, StringComparison.OrdinalIgnoreCase))
                        _selectedFolder = renamed.Name;
                    RefreshFoldersAndRecordings();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void OnDeleteFolder(string folderName)
        {
            StopAudioPlayback();
            var res = MessageBox.Show(
                "Delete voice folder \"" + folderName + "\" and all recordings inside it?",
                "Delete Folder",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                _storage.DeleteFolder(true, folderName);
                RefreshFoldersAndRecordings();
            }
        }

        private void OnRenameRecording(VoiceNoteItem item)
        {
            if (string.Equals(_playingFilePath, item.FilePath, StringComparison.OrdinalIgnoreCase))
                StopAudioPlayback();

            var dlg = new SaveNameDialog(_theme, "Rename Recording", "Enter a new name for this audio file.", item.Title, "Rename");
            dlg.Owner = _getOwnerWindow();
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.EnteredName))
            {
                try
                {
                    _storage.RenameFile(item.FilePath, dlg.EnteredName);
                    RefreshFoldersAndRecordings();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "CalmNote", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void OnDeleteRecording(VoiceNoteItem item)
        {
            if (string.Equals(_playingFilePath, item.FilePath, StringComparison.OrdinalIgnoreCase))
                StopAudioPlayback();

            var res = MessageBox.Show("Delete voice recording \"" + item.Title + "\"?", "Delete Recording", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                _storage.DeleteFile(item.FilePath);
                RefreshFoldersAndRecordings();
            }
        }

        public void Dispose()
        {
            _uiTimer.Stop();
            StopAudioPlayback();
            _recorder.Dispose();
        }
    }
}
