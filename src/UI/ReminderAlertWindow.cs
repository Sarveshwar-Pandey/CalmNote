using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CalmNote.Models;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// High-visibility, always-on-top pop-up alert when a reminder's time expires.
    /// Displays the task in a large, unmistakable font with live overdue elapsed counter,
    /// Snooze buttons, and Done/Dismiss.
    /// </summary>
    public class ReminderAlertWindow : Window
    {
        private readonly ReminderItem _reminder;
        private readonly Action<string> _onDone;
        private readonly Action<string, int> _onSnooze;
        private readonly TextBlock _overdueText;
        private readonly DispatcherTimer _overdueTimer;

        public ReminderAlertWindow(
            ThemePalette theme,
            ReminderItem reminder,
            Action<string> onDone,
            Action<string, int> onSnooze)
        {
            _reminder = reminder;
            _onDone = onDone;
            _onSnooze = onSnooze;

            Title = "Reminder — CalmNote";
            Width = 540;
            MinHeight = 290;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            ShowActivated = true;
            ShowInTaskbar = true;

            var outer = new Border
            {
                Background = theme.Card,
                BorderBrush = theme.AccentTerra,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(28, 24, 28, 24),
                Margin = new Thickness(14),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 32,
                    ShadowDepth = 6,
                    Opacity = theme.IsDark ? 0.6 : 0.25,
                    Color = Colors.Black
                }
            };

            var root = new StackPanel();

            // Top badge row: Bell icon + "TIME'S UP" + live overdue timer
            var badgeRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };

            var pill = new Border
            {
                Background = theme.AccentTerraSoft,
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 5, 12, 5),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            var pillStack = new StackPanel { Orientation = Orientation.Horizontal };
            var bell = UiFactory.CreateIcon(UiFactory.IconBell, 15, theme.AccentTerra, 2.0);
            bell.Margin = new Thickness(0, 0, 6, 0);
            pillStack.Children.Add(bell);
            pillStack.Children.Add(new TextBlock
            {
                Text = "TIME'S UP",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = theme.AccentTerra,
                VerticalAlignment = VerticalAlignment.Center
            });
            pill.Child = pillStack;
            DockPanel.SetDock(pill, Dock.Left);
            badgeRow.Children.Add(pill);

            _overdueText = new TextBlock
            {
                Text = "Just now",
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = theme.AccentTerra,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            badgeRow.Children.Add(_overdueText);

            root.Children.Add(badgeRow);

            // Scheduled time subtitle
            root.Children.Add(new TextBlock
            {
                Text = "Scheduled for " + reminder.TriggerAt.ToString("hh:mm tt • ddd, MMM dd"),
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                Foreground = theme.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 10)
            });

            // HUGE, crisp, unmistakable Task display
            double taskFontSize = reminder.Task.Length > 60 ? 28 : (reminder.Task.Length > 30 ? 34 : 42);
            var taskBox = new Border
            {
                Background = theme.Sidebar,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 22, 20, 22),
                Margin = new Thickness(0, 4, 0, 22)
            };
            taskBox.Child = new TextBlock
            {
                Text = reminder.Task,
                FontFamily = UiFactory.AppFont,
                FontSize = taskFontSize,
                FontWeight = FontWeights.Bold,
                Foreground = theme.TextPrimary,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = taskFontSize * 1.22
            };
            root.Children.Add(taskBox);

            // Action buttons row
            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var snooze5Btn = UiFactory.CreatePillButton(
                "Snooze 5 min",
                theme.Sidebar,
                theme.TextPrimary,
                theme.Hover,
                new Thickness(16, 10, 16, 10),
                13,
                8,
                theme.Border);
            snooze5Btn.Margin = new Thickness(0, 0, 10, 0);
            snooze5Btn.Click += (s, e) => { _onSnooze(_reminder.Id, 5); Close(); };

            var snooze10Btn = UiFactory.CreatePillButton(
                "Snooze 10 min",
                theme.Sidebar,
                theme.TextPrimary,
                theme.Hover,
                new Thickness(16, 10, 16, 10),
                13,
                8,
                theme.Border);
            snooze10Btn.Margin = new Thickness(0, 0, 12, 0);
            snooze10Btn.Click += (s, e) => { _onSnooze(_reminder.Id, 10); Close(); };

            var doneBtn = UiFactory.CreatePillButton(
                "Done / Dismiss",
                theme.AccentSage,
                Brushes.White,
                theme.AccentSage,
                new Thickness(24, 10, 24, 10),
                13.5,
                8);
            doneBtn.Click += (s, e) => { _onDone(_reminder.Id); Close(); };

            actions.Children.Add(snooze5Btn);
            actions.Children.Add(snooze10Btn);
            actions.Children.Add(doneBtn);
            root.Children.Add(actions);

            outer.Child = root;
            Content = outer;

            outer.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            _overdueTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _overdueTimer.Tick += (s, e) => UpdateOverdueText();
            _overdueTimer.Start();
            UpdateOverdueText();

            Loaded += (s, e) =>
            {
                NativeInterop.ApplyWindows11RoundedCorners(new WindowInteropHelper(this).Handle);
                Activate();
                if (_reminder.PlaySound)
                {
                    NativeInterop.PlayGentleChime();
                }
            };

            Closed += (s, e) => _overdueTimer.Stop();
        }

        private void UpdateOverdueText()
        {
            TimeSpan elapsed = DateTime.Now - _reminder.TriggerAt;
            if (elapsed.TotalSeconds < 2)
            {
                _overdueText.Text = "Time's up now";
            }
            else if (elapsed.TotalHours >= 1)
            {
                _overdueText.Text = "Overdue by " + elapsed.ToString(@"hh\:mm\:ss");
            }
            else
            {
                _overdueText.Text = "Overdue by " + elapsed.ToString(@"mm\:ss");
            }
        }
    }
}
