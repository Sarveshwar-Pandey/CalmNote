using System;
using System.Diagnostics;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using CalmNote.Models;
using CalmNote.Services;
using Forms = System.Windows.Forms;

namespace CalmNote.UI
{
    public class MainWindow : Window
    {
        private const int HotkeyId = 9001;

        private readonly StorageService _storage;
        private readonly ReminderService _reminderService;
        private readonly AppSettings _settings;
        private ThemePalette _theme;

        private Border _rootBorder;
        private Border _headerBar;
        private ContentControl _bodyHost;
        private Button _notesTabBtn;
        private Button _remindersTabBtn;
        private Button _pinBtn;
        private Button _themeBtn;

        private NotesHomeView _notesHomeView;
        private TextNotesView _textNotesView;
        private VoiceNotesView _voiceNotesView;
        private RemindersView _remindersView;

        private string _activeRoute = "NotesHome"; // NotesHome, TextNotes, VoiceNotes, Reminders
        private Forms.NotifyIcon _trayIcon;
        private HwndSource _hwndSource;
        private bool _forceExit;

        public MainWindow(StorageService storage)
        {
            _storage = storage;
            _settings = _storage.LoadSettings();
            _theme = _settings.DarkMode ? ThemePalette.CreateDark() : ThemePalette.CreateLight();
            _reminderService = new ReminderService(_storage);
            _reminderService.ReminderTriggered += OnReminderTriggered;
            _reminderService.RemindersChanged += () => Dispatcher.BeginInvoke(new Action(UpdateReminderTabLabel));

            Title = "CalmNote";
            Width = Math.Max(680, _settings.WindowWidth);
            Height = Math.Max(480, _settings.WindowHeight);
            MinWidth = 660;
            MinHeight = 460;
            Topmost = _settings.AlwaysOnTop;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            Background = _theme.Canvas;

            if (!double.IsNaN(_settings.WindowLeft) && !double.IsNaN(_settings.WindowTop)
                && _settings.WindowLeft >= -50 && _settings.WindowTop >= -50)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = _settings.WindowLeft;
                Top = _settings.WindowTop;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            // Native Windows 11 WindowChrome for smooth edge resizing and drop shadow
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(6),
                CornerRadius = new CornerRadius(10),
                GlassFrameThickness = new Thickness(0)
            });

            InitializeViews();
            BuildShell();
            SetupTrayIcon();

            SourceInitialized += OnSourceInitialized;
            Closing += OnWindowClosing;
            Closed += OnWindowClosed;
        }

        private void InitializeViews()
        {
            _notesHomeView = new NotesHomeView(
                _storage,
                _theme,
                () => Navigate("TextNotes"),
                () => Navigate("VoiceNotes"));

            _textNotesView = new TextNotesView(
                _storage,
                _theme,
                () => Navigate("NotesHome"),
                () => this);

            _voiceNotesView = new VoiceNotesView(
                _storage,
                _theme,
                () => Navigate("NotesHome"),
                () => this);

            _remindersView = new RemindersView(_reminderService, _theme);
        }

        private void BuildShell()
        {
            Background = _theme.Canvas;

            _rootBorder = new Border
            {
                Background = _theme.Canvas,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1)
            };

            var dock = new DockPanel { LastChildFill = true };

            // --- Minimal Notion-inspired Top Header ---
            _headerBar = new Border
            {
                Background = _theme.Sidebar,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14, 8, 10, 8)
            };
            _headerBar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Brand
            var brandStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            brandStack.Children.Add(new Border
            {
                Width = 9,
                Height = 9,
                CornerRadius = new CornerRadius(4.5),
                Background = _theme.AccentSage,
                Margin = new Thickness(0, 0, 8, 0)
            });
            brandStack.Children.Add(new TextBlock
            {
                Text = "CalmNote",
                FontFamily = UiFactory.AppFont,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary
            });
            Grid.SetColumn(brandStack, 0);
            headerGrid.Children.Add(brandStack);

            // Center: Segmented Navigation (Notes | Reminders)
            var navBorder = new Border
            {
                Background = _theme.Canvas,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(3)
            };
            var navStack = new StackPanel { Orientation = Orientation.Horizontal };

            _notesTabBtn = UiFactory.CreatePillButton("Notes", Brushes.Transparent, _theme.TextSecondary, _theme.Hover, new Thickness(14, 4, 14, 4), 12.5, 6);
            _notesTabBtn.Click += (s, e) => Navigate("NotesHome");

            _remindersTabBtn = UiFactory.CreatePillButton("Reminders", Brushes.Transparent, _theme.TextSecondary, _theme.Hover, new Thickness(14, 4, 14, 4), 12.5, 6);
            _remindersTabBtn.Margin = new Thickness(2, 0, 0, 0);
            _remindersTabBtn.Click += (s, e) => Navigate("Reminders");

            navStack.Children.Add(_notesTabBtn);
            navStack.Children.Add(_remindersTabBtn);
            navBorder.Child = navStack;
            Grid.SetColumn(navBorder, 1);
            headerGrid.Children.Add(navBorder);

            // Right: Pin on Top, Dark/Light Theme, Minimize, Hide to Tray
            var rightStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            _pinBtn = UiFactory.CreatePillButton(
                Topmost ? "Pinned" : "Pin",
                Topmost ? _theme.AccentSlateSoft : Brushes.Transparent,
                Topmost ? _theme.AccentSlate : _theme.TextSecondary,
                _theme.Hover,
                new Thickness(9, 4, 9, 4),
                11.5,
                6);
            _pinBtn.ToolTip = "Keep CalmNote floating on top of any screen";
            _pinBtn.Margin = new Thickness(0, 0, 4, 0);
            _pinBtn.Click += (s, e) => TogglePin();

            _themeBtn = UiFactory.CreateIconButton(
                UiFactory.IconSunMoon,
                14,
                _theme.TextSecondary,
                _theme.Hover,
                _theme.IsDark ? "Switch to Warm Light Mode" : "Switch to Soothing Dark Mode",
                28);
            _themeBtn.Margin = new Thickness(0, 0, 4, 0);
            _themeBtn.Click += (s, e) => ToggleTheme();

            var minBtn = UiFactory.CreatePillButton("—", Brushes.Transparent, _theme.TextSecondary, _theme.Hover, new Thickness(8, 2, 8, 4), 12, 6);
            minBtn.ToolTip = "Minimize";
            minBtn.Click += (s, e) => WindowState = WindowState.Minimized;

            var closeBtn = UiFactory.CreatePillButton("✕", Brushes.Transparent, _theme.TextSecondary, _theme.AccentTerraSoft, new Thickness(8, 3, 8, 3), 12, 6);
            closeBtn.ToolTip = "Hide to System Tray (reminders stay active)";
            closeBtn.Click += (s, e) => Hide();

            rightStack.Children.Add(_pinBtn);
            rightStack.Children.Add(_themeBtn);
            rightStack.Children.Add(minBtn);
            rightStack.Children.Add(closeBtn);
            Grid.SetColumn(rightStack, 2);
            headerGrid.Children.Add(rightStack);

            _headerBar.Child = headerGrid;
            DockPanel.SetDock(_headerBar, Dock.Top);
            dock.Children.Add(_headerBar);

            // Body host
            _bodyHost = new ContentControl();
            dock.Children.Add(_bodyHost);

            _rootBorder.Child = dock;
            Content = _rootBorder;

            Navigate(_activeRoute);
            UpdateReminderTabLabel();
        }

        private void Navigate(string route)
        {
            _activeRoute = route;
            switch (route)
            {
                case "TextNotes":
                    _bodyHost.Content = _textNotesView;
                    break;
                case "VoiceNotes":
                    _bodyHost.Content = _voiceNotesView;
                    break;
                case "Reminders":
                    _bodyHost.Content = _remindersView;
                    break;
                default:
                    _notesHomeView.RefreshCounts();
                    _bodyHost.Content = _notesHomeView;
                    break;
            }

            bool isNotes = route != "Reminders";
            _notesTabBtn.Background = isNotes ? _theme.Selected : Brushes.Transparent;
            _notesTabBtn.Foreground = isNotes ? _theme.TextPrimary : _theme.TextSecondary;
            _remindersTabBtn.Background = !isNotes ? _theme.Selected : Brushes.Transparent;
            _remindersTabBtn.Foreground = !isNotes ? _theme.TextPrimary : _theme.TextSecondary;
        }

        private void UpdateReminderTabLabel()
        {
            if (_remindersTabBtn == null) return;
            int count = _reminderService.ActiveCount;
            _remindersTabBtn.Content = count > 0 ? "Reminders (" + count + ")" : "Reminders";
        }

        private void TogglePin()
        {
            Topmost = !Topmost;
            _settings.AlwaysOnTop = Topmost;
            _storage.SaveSettings(_settings);

            _pinBtn.Content = Topmost ? "Pinned" : "Pin";
            _pinBtn.Background = Topmost ? _theme.AccentSlateSoft : Brushes.Transparent;
            _pinBtn.Foreground = Topmost ? _theme.AccentSlate : _theme.TextSecondary;
        }

        private void ToggleTheme()
        {
            _settings.DarkMode = !_settings.DarkMode;
            _storage.SaveSettings(_settings);
            _theme = _settings.DarkMode ? ThemePalette.CreateDark() : ThemePalette.CreateLight();

            _notesHomeView.ApplyTheme(_theme);
            _textNotesView.ApplyTheme(_theme);
            _voiceNotesView.ApplyTheme(_theme);
            _remindersView.ApplyTheme(_theme);
            BuildShell();
        }

        private void OnReminderTriggered(ReminderItem item)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var alert = new ReminderAlertWindow(
                    _theme,
                    item,
                    id => _reminderService.MarkCompleted(id),
                    (id, mins) => _reminderService.Snooze(id, mins));
                alert.Show();
                alert.Activate();
            }));
        }

        public void ShowAndFocusPopup()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Focus();
        }

        private void TogglePopupVisibility()
        {
            if (IsVisible && IsActive && WindowState != WindowState.Minimized)
            {
                Hide();
            }
            else
            {
                ShowAndFocusPopup();
            }
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = CreateAppTrayIcon(),
                Text = "CalmNote — Notes & Reminders (Ctrl+Shift+Space)",
                Visible = true
            };

            _trayIcon.Click += (s, e) =>
            {
                var me = e as Forms.MouseEventArgs;
                if (me != null && me.Button == Forms.MouseButtons.Left)
                {
                    Dispatcher.BeginInvoke(new Action(ShowAndFocusPopup));
                }
            };

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open CalmNote (Ctrl+Shift+Space)", null, (s, e) => Dispatcher.BeginInvoke(new Action(ShowAndFocusPopup)));
            menu.Items.Add("Reminders", null, (s, e) => Dispatcher.BeginInvoke(new Action(() => { ShowAndFocusPopup(); Navigate("Reminders"); })));
            menu.Items.Add("Open Notes Folder", null, (s, e) =>
            {
                try { Process.Start("explorer.exe", _storage.RootDir); } catch { }
            });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit CalmNote", null, (s, e) =>
            {
                _forceExit = true;
                Dispatcher.BeginInvoke(new Action(Close));
            });

            _trayIcon.ContextMenuStrip = menu;
        }

        private static Drawing.Icon CreateAppTrayIcon()
        {
            using (var bmp = new Drawing.Bitmap(32, 32))
            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Drawing.Color.Transparent);
                using (var bg = new Drawing.SolidBrush(Drawing.Color.FromArgb(71, 120, 97)))
                {
                    g.FillEllipse(bg, 2, 2, 28, 28);
                }
                using (var pen = new Drawing.Pen(Drawing.Color.White, 2.4f))
                {
                    g.DrawLine(pen, 10, 12, 22, 12);
                    g.DrawLine(pen, 10, 17, 20, 17);
                    g.DrawLine(pen, 10, 22, 16, 22);
                }
                return Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            NativeInterop.ApplyWindows11RoundedCorners(hwnd);

            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
                NativeInterop.RegisterHotKey(
                    hwnd,
                    HotkeyId,
                    NativeInterop.MOD_CONTROL | NativeInterop.MOD_SHIFT | NativeInterop.MOD_NOREPEAT,
                    NativeInterop.VK_SPACE);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeInterop.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
            {
                TogglePopupVisibility();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
            _storage.SaveSettings(_settings);

            if (!_forceExit)
            {
                e.Cancel = true;
                Hide();
            }
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            if (_hwndSource != null)
            {
                NativeInterop.UnregisterHotKey(_hwndSource.Handle, HotkeyId);
                _hwndSource.RemoveHook(WndProc);
            }
            _reminderService.Stop();
            _voiceNotesView.Dispose();
            _remindersView.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }
    }
}
