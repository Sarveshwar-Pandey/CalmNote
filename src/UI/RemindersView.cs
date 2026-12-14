using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CalmNote.Models;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// Minimal clock-inspired Reminder view with live digital clock,
    /// Clock Time & Countdown modes, quick presets, and live countdown list.
    /// </summary>
    public class RemindersView : UserControl, IDisposable
    {
        private readonly ReminderService _reminderService;
        private ThemePalette _theme;
        private bool _isCountdownMode = true;

        private readonly DispatcherTimer _clockTimer;
        private TextBlock _liveClockText;
        private TextBlock _liveDateText;

        private TextBox _taskBox;
        private CheckBox _soundCheck;
        private Button _countdownTabBtn;
        private Button _clockTabBtn;
        private StackPanel _countdownInputsPanel;
        private StackPanel _clockInputsPanel;

        // Countdown inputs
        private TextBox _cdHoursBox;
        private TextBox _cdMinsBox;
        private TextBox _cdSecsBox;

        // Clock time inputs
        private ComboBox _clkHourCombo;
        private ComboBox _clkMinCombo;
        private ComboBox _clkAmPmCombo;
        private DatePicker _clkDatePicker;

        private StackPanel _activeListPanel;
        private StackPanel _completedListPanel;
        private readonly List<Tuple<ReminderItem, TextBlock>> _liveCountdownLabels = new List<Tuple<ReminderItem, TextBlock>>();

        public RemindersView(ReminderService reminderService, ThemePalette theme)
        {
            _reminderService = reminderService;
            _theme = theme;
            _reminderService.RemindersChanged += () => Dispatcher.BeginInvoke(new Action(RefreshLists));

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += OnClockTick;
            _clockTimer.Start();

            BuildUi();
            RefreshLists();
            UpdateClockDisplay();
        }

        public void ApplyTheme(ThemePalette theme)
        {
            string currentTask = _taskBox != null ? _taskBox.Text : string.Empty;
            _theme = theme;
            BuildUi();
            if (_taskBox != null) _taskBox.Text = currentTask;
            RefreshLists();
            UpdateClockDisplay();
        }

        private void BuildUi()
        {
            var scroll = new ScrollViewer
            {
                Background = _theme.Canvas,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            var root = new StackPanel
            {
                Margin = new Thickness(24, 18, 24, 24)
            };

            // --- Live Digital Clock Header ---
            var clockCard = new Border
            {
                Background = _theme.Sidebar,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 14, 20, 14),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var clockDock = new DockPanel();

            var clockLeft = new StackPanel();
            _liveClockText = new TextBlock
            {
                Text = DateTime.Now.ToString("hh:mm:ss tt"),
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"),
                FontSize = 28,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary
            };
            _liveDateText = new TextBlock
            {
                Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy"),
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            };
            clockLeft.Children.Add(_liveClockText);
            clockLeft.Children.Add(_liveDateText);
            clockDock.Children.Add(clockLeft);

            var clockBadge = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                Background = _theme.AccentSlateSoft,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiFactory.CreateIcon(UiFactory.IconClock, 22, _theme.AccentSlate, 1.8)
            };
            DockPanel.SetDock(clockBadge, Dock.Right);
            clockDock.Children.Add(clockBadge);

            clockCard.Child = clockDock;
            root.Children.Add(clockCard);

            // --- Create Reminder Card ---
            var createCard = new Border
            {
                Background = _theme.Card,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(0, 0, 0, 18)
            };
            var createStack = new StackPanel();

            // Mode switcher + Title
            var modeRow = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            modeRow.Children.Add(new TextBlock
            {
                Text = "New Reminder",
                FontFamily = UiFactory.AppFont,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });

            var modeTabs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _countdownTabBtn = UiFactory.CreatePillButton(
                "Countdown",
                _isCountdownMode ? _theme.AccentSlateSoft : Brushes.Transparent,
                _isCountdownMode ? _theme.AccentSlate : _theme.TextSecondary,
                _theme.Hover,
                new Thickness(11, 5, 11, 5),
                12,
                6);
            _countdownTabBtn.Margin = new Thickness(0, 0, 4, 0);
            _countdownTabBtn.Click += (s, e) => SwitchMode(true);

            _clockTabBtn = UiFactory.CreatePillButton(
                "Clock Time",
                !_isCountdownMode ? _theme.AccentSlateSoft : Brushes.Transparent,
                !_isCountdownMode ? _theme.AccentSlate : _theme.TextSecondary,
                _theme.Hover,
                new Thickness(11, 5, 11, 5),
                12,
                6);
            _clockTabBtn.Click += (s, e) => SwitchMode(false);

            modeTabs.Children.Add(_countdownTabBtn);
            modeTabs.Children.Add(_clockTabBtn);
            DockPanel.SetDock(modeTabs, Dock.Right);
            modeRow.Children.Add(modeTabs);
            createStack.Children.Add(modeRow);

            // Task input
            createStack.Children.Add(new TextBlock
            {
                Text = "Task (shown in large font when time is up)",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(0, 0, 0, 5)
            });

            _taskBox = UiFactory.CreateStyledTextBox(_theme, "e.g. Call client, Take a short break...", 13.5);
            _taskBox.Height = 36;
            _taskBox.Margin = new Thickness(0, 0, 0, 12);
            _taskBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { e.Handled = true; OnAddReminder(); }
            };
            createStack.Children.Add(_taskBox);

            // Countdown inputs panel
            _countdownInputsPanel = BuildCountdownInputs();
            _countdownInputsPanel.Visibility = _isCountdownMode ? Visibility.Visible : Visibility.Collapsed;
            createStack.Children.Add(_countdownInputsPanel);

            // Clock time inputs panel
            _clockInputsPanel = BuildClockInputs();
            _clockInputsPanel.Visibility = !_isCountdownMode ? Visibility.Visible : Visibility.Collapsed;
            createStack.Children.Add(_clockInputsPanel);

            // Bottom row: Sound checkbox + Set Reminder button
            var submitRow = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
            _soundCheck = new CheckBox
            {
                Content = "Play gentle chime",
                IsChecked = true,
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                Foreground = _theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_soundCheck, Dock.Left);
            submitRow.Children.Add(_soundCheck);

            var setBtn = UiFactory.CreatePillButton(
                "Set Reminder",
                _theme.AccentSlate,
                Brushes.White,
                _theme.AccentSlate,
                new Thickness(18, 8, 18, 8),
                12.5,
                8);
            setBtn.HorizontalAlignment = HorizontalAlignment.Right;
            setBtn.Click += (s, e) => OnAddReminder();
            submitRow.Children.Add(setBtn);

            createStack.Children.Add(submitRow);
            createCard.Child = createStack;
            root.Children.Add(createCard);

            // --- Upcoming Reminders Section ---
            root.Children.Add(new TextBlock
            {
                Text = "UPCOMING REMINDERS",
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextMuted,
                Margin = new Thickness(2, 0, 0, 8)
            });

            _activeListPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            root.Children.Add(_activeListPanel);

            // --- Completed Section ---
            var compHeader = new DockPanel { Margin = new Thickness(2, 4, 0, 8) };
            var clearBtn = UiFactory.CreatePillButton("Clear", Brushes.Transparent, _theme.TextMuted, _theme.Hover, new Thickness(8, 2, 8, 2), 11, 5);
            clearBtn.Click += (s, e) => _reminderService.ClearCompleted();
            DockPanel.SetDock(clearBtn, Dock.Right);
            compHeader.Children.Add(clearBtn);
            compHeader.Children.Add(new TextBlock
            {
                Text = "COMPLETED",
                FontFamily = UiFactory.AppFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            });
            root.Children.Add(compHeader);

            _completedListPanel = new StackPanel();
            root.Children.Add(_completedListPanel);

            scroll.Content = root;
            Content = scroll;
        }

        private StackPanel BuildCountdownInputs()
        {
            var panel = new StackPanel();

            // Quick preset pills
            var presets = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            AddPresetPill(presets, "1m", 0, 1, 0);
            AddPresetPill(presets, "5m", 0, 5, 0);
            AddPresetPill(presets, "10m", 0, 10, 0);
            AddPresetPill(presets, "15m", 0, 15, 0);
            AddPresetPill(presets, "30m", 0, 30, 0);
            AddPresetPill(presets, "1h", 1, 0, 0);
            panel.Children.Add(presets);

            // Custom H : M : S boxes
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _cdHoursBox = CreateNumberBox("0");
            _cdMinsBox = CreateNumberBox("5");
            _cdSecsBox = CreateNumberBox("0");

            row.Children.Add(_cdHoursBox);
            row.Children.Add(MakeUnitLabel("hr"));
            row.Children.Add(_cdMinsBox);
            row.Children.Add(MakeUnitLabel("min"));
            row.Children.Add(_cdSecsBox);
            row.Children.Add(MakeUnitLabel("sec"));
            panel.Children.Add(row);

            return panel;
        }

        private void AddPresetPill(StackPanel container, string label, int h, int m, int s)
        {
            var btn = UiFactory.CreatePillButton(
                "+ " + label,
                _theme.Sidebar,
                _theme.TextPrimary,
                _theme.Hover,
                new Thickness(10, 4, 10, 4),
                11.5,
                12,
                _theme.Border);
            btn.Margin = new Thickness(0, 0, 6, 0);
            btn.Click += (sender, e) =>
            {
                _cdHoursBox.Text = h.ToString();
                _cdMinsBox.Text = m.ToString();
                _cdSecsBox.Text = s.ToString();
            };
            container.Children.Add(btn);
        }

        private TextBox CreateNumberBox(string initial)
        {
            var tb = UiFactory.CreateStyledTextBox(_theme, "", 13);
            tb.Text = initial;
            tb.Width = 54;
            tb.Height = 32;
            tb.HorizontalContentAlignment = HorizontalAlignment.Center;
            return tb;
        }

        private TextBlock MakeUnitLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                Foreground = _theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 12, 0)
            };
        }

        private StackPanel BuildClockInputs()
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            DateTime def = DateTime.Now.AddMinutes(5);
            int hour12 = def.Hour % 12;
            if (hour12 == 0) hour12 = 12;

            _clkHourCombo = new ComboBox { Width = 58, Height = 32, FontFamily = UiFactory.AppFont, FontSize = 13 };
            for (int h = 1; h <= 12; h++) _clkHourCombo.Items.Add(h.ToString("00"));
            _clkHourCombo.SelectedItem = hour12.ToString("00");

            _clkMinCombo = new ComboBox { Width = 58, Height = 32, FontFamily = UiFactory.AppFont, FontSize = 13 };
            for (int m = 0; m < 60; m++) _clkMinCombo.Items.Add(m.ToString("00"));
            _clkMinCombo.SelectedItem = def.Minute.ToString("00");

            _clkAmPmCombo = new ComboBox { Width = 62, Height = 32, FontFamily = UiFactory.AppFont, FontSize = 13, Margin = new Thickness(6, 0, 10, 0) };
            _clkAmPmCombo.Items.Add("AM");
            _clkAmPmCombo.Items.Add("PM");
            _clkAmPmCombo.SelectedItem = def.Hour >= 12 ? "PM" : "AM";

            _clkDatePicker = new DatePicker
            {
                SelectedDate = def.Date,
                Height = 32,
                Width = 135,
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            panel.Children.Add(_clkHourCombo);
            panel.Children.Add(new TextBlock
            {
                Text = ":",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = _theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            });
            panel.Children.Add(_clkMinCombo);
            panel.Children.Add(_clkAmPmCombo);
            panel.Children.Add(_clkDatePicker);

            return panel;
        }

        private void SwitchMode(bool countdown)
        {
            _isCountdownMode = countdown;
            _countdownInputsPanel.Visibility = countdown ? Visibility.Visible : Visibility.Collapsed;
            _clockInputsPanel.Visibility = !countdown ? Visibility.Visible : Visibility.Collapsed;

            _countdownTabBtn.Background = countdown ? _theme.AccentSlateSoft : Brushes.Transparent;
            _countdownTabBtn.Foreground = countdown ? _theme.AccentSlate : _theme.TextSecondary;
            _clockTabBtn.Background = !countdown ? _theme.AccentSlateSoft : Brushes.Transparent;
            _clockTabBtn.Foreground = !countdown ? _theme.AccentSlate : _theme.TextSecondary;
        }

        private void OnAddReminder()
        {
            string task = (_taskBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(task))
            {
                MessageBox.Show("Please enter a task to be reminded about.", "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                _taskBox.Focus();
                return;
            }

            DateTime triggerAt;
            if (_isCountdownMode)
            {
                int h = 0, m = 0, s = 0;
                int.TryParse(_cdHoursBox.Text, out h);
                int.TryParse(_cdMinsBox.Text, out m);
                int.TryParse(_cdSecsBox.Text, out s);
                if (h < 0) h = 0;
                if (m < 0) m = 0;
                if (s < 0) s = 0;

                TimeSpan span = new TimeSpan(h, m, s);
                if (span.TotalSeconds < 1)
                {
                    MessageBox.Show("Please enter a countdown duration of at least 1 second.", "CalmNote", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                triggerAt = DateTime.Now.Add(span);
            }
            else
            {
                DateTime date = _clkDatePicker.SelectedDate ?? DateTime.Today;
                int hour12 = int.Parse(_clkHourCombo.SelectedItem as string ?? "12");
                int minute = int.Parse(_clkMinCombo.SelectedItem as string ?? "00");
                string ampm = _clkAmPmCombo.SelectedItem as string ?? "AM";

                int hour24 = hour12 % 12;
                if (ampm == "PM") hour24 += 12;

                triggerAt = new DateTime(date.Year, date.Month, date.Day, hour24, minute, 0);
                if (triggerAt <= DateTime.Now)
                {
                    // If chosen time already passed today, gently advance to tomorrow
                    if (date.Date == DateTime.Today)
                        triggerAt = triggerAt.AddDays(1);
                }
            }

            bool playSound = _soundCheck.IsChecked == true;
            _reminderService.AddReminder(task, triggerAt, playSound);
            _taskBox.Text = string.Empty;
        }

        private void RefreshLists()
        {
            if (_activeListPanel == null) return;
            _activeListPanel.Children.Clear();
            _liveCountdownLabels.Clear();

            var active = _reminderService.GetActiveReminders();
            if (active.Count == 0)
            {
                _activeListPanel.Children.Add(new TextBlock
                {
                    Text = "No active reminders. Set one above and CalmNote will pop up when time is up.",
                    FontFamily = UiFactory.AppFont,
                    FontSize = 12.5,
                    Foreground = _theme.TextMuted,
                    Margin = new Thickness(4, 6, 4, 6)
                });
            }
            else
            {
                foreach (var r in active)
                {
                    _activeListPanel.Children.Add(CreateActiveReminderCard(r));
                }
            }

            _completedListPanel.Children.Clear();
            var completed = _reminderService.GetCompletedReminders();
            if (completed.Count == 0)
            {
                _completedListPanel.Children.Add(new TextBlock
                {
                    Text = "No completed reminders yet.",
                    FontFamily = UiFactory.AppFont,
                    FontSize = 12,
                    Foreground = _theme.TextMuted,
                    Margin = new Thickness(4, 2, 4, 6)
                });
            }
            else
            {
                foreach (var r in completed)
                {
                    _completedListPanel.Children.Add(CreateCompletedCard(r));
                }
            }

            UpdateCountdownLabels();
        }

        private Border CreateActiveReminderCard(ReminderItem r)
        {
            bool overdue = DateTime.Now >= r.TriggerAt;

            var card = new Border
            {
                Background = _theme.Card,
                BorderBrush = overdue ? _theme.AccentTerra : _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 12, 11),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var dock = new DockPanel();

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var doneBtn = UiFactory.CreateIconButton(UiFactory.IconCheck, 14, _theme.AccentSage, _theme.AccentSageSoft, "Mark Done", 28);
            doneBtn.Click += (s, e) => _reminderService.MarkCompleted(r.Id);
            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 13, _theme.AccentTerra, _theme.AccentTerraSoft, "Delete", 28);
            delBtn.Click += (s, e) => _reminderService.DeleteReminder(r.Id);
            actions.Children.Add(doneBtn);
            actions.Children.Add(delBtn);
            DockPanel.SetDock(actions, Dock.Right);
            dock.Children.Add(actions);

            var countdownPill = new Border
            {
                Background = overdue ? _theme.AccentTerraSoft : _theme.AccentSlateSoft,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var cdText = new TextBlock
            {
                FontFamily = new FontFamily("Consolas, Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = overdue ? _theme.AccentTerra : _theme.AccentSlate
            };
            countdownPill.Child = cdText;
            DockPanel.SetDock(countdownPill, Dock.Right);
            dock.Children.Add(countdownPill);
            _liveCountdownLabels.Add(Tuple.Create(r, cdText));

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = r.Task,
                FontFamily = UiFactory.AppFont,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                TextWrapping = TextWrapping.Wrap
            });
            info.Children.Add(new TextBlock
            {
                Text = r.TriggerAt.ToString("hh:mm:ss tt  •  ddd, MMM dd"),
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0)
            });
            dock.Children.Add(info);

            card.Child = dock;
            return card;
        }

        private Border CreateCompletedCard(ReminderItem r)
        {
            var card = new Border
            {
                Background = _theme.Sidebar,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 5),
                Opacity = 0.78
            };

            var dock = new DockPanel();
            var delBtn = UiFactory.CreateIconButton(UiFactory.IconTrash, 12, _theme.TextMuted, _theme.Hover, "Remove", 24);
            delBtn.Click += (s, e) => _reminderService.DeleteReminder(r.Id);
            DockPanel.SetDock(delBtn, Dock.Right);
            dock.Children.Add(delBtn);

            var tb = new TextBlock
            {
                Text = r.Task + "   (" + r.TriggerAt.ToString("MMM dd, hh:mm tt") + ")",
                FontFamily = UiFactory.AppFont,
                FontSize = 12,
                Foreground = _theme.TextSecondary,
                TextDecorations = TextDecorations.Strikethrough,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            dock.Children.Add(tb);

            card.Child = dock;
            return card;
        }

        private void OnClockTick(object sender, EventArgs e)
        {
            UpdateClockDisplay();
            UpdateCountdownLabels();
        }

        private void UpdateClockDisplay()
        {
            if (_liveClockText == null) return;
            DateTime now = DateTime.Now;
            _liveClockText.Text = now.ToString("hh:mm:ss tt");
            _liveDateText.Text = now.ToString("dddd, MMMM dd, yyyy");
        }

        private void UpdateCountdownLabels()
        {
            DateTime now = DateTime.Now;
            foreach (var pair in _liveCountdownLabels)
            {
                TimeSpan diff = pair.Item1.TriggerAt - now;
                if (diff.TotalSeconds <= 0)
                {
                    TimeSpan over = -diff;
                    pair.Item2.Text = "Overdue " + (over.TotalHours >= 1 ? over.ToString(@"hh\:mm\:ss") : over.ToString(@"mm\:ss"));
                }
                else if (diff.TotalDays >= 1)
                {
                    pair.Item2.Text = string.Format("in {0}d {1:00}h", (int)diff.TotalDays, diff.Hours);
                }
                else if (diff.TotalHours >= 1)
                {
                    pair.Item2.Text = "in " + diff.ToString(@"hh\:mm\:ss");
                }
                else
                {
                    pair.Item2.Text = "in " + diff.ToString(@"mm\:ss");
                }
            }
        }

        public void Dispose()
        {
            _clockTimer.Stop();
        }
    }
}
