using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// Minimal Notion-styled naming dialog.
    /// Pre-fills the default name (e.g., current date/time) and selects ALL text automatically
    /// so the moment the user starts typing, the default date is immediately replaced.
    /// </summary>
    public class SaveNameDialog : Window
    {
        private readonly TextBox _nameBox;
        private readonly ComboBox _folderCombo;

        public string EnteredName { get; private set; }
        public string SelectedFolder { get; private set; }

        public SaveNameDialog(
            ThemePalette theme,
            string dialogTitle,
            string subtitle,
            string defaultValue,
            string confirmButtonText = "Save",
            List<string> folders = null,
            string currentFolder = null)
        {
            Title = dialogTitle;
            Width = 390;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Topmost = true;
            ShowInTaskbar = false;

            var outer = new Border
            {
                Background = theme.Card,
                BorderBrush = theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(10),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 22,
                    ShadowDepth = 4,
                    Opacity = theme.IsDark ? 0.45 : 0.16,
                    Color = Colors.Black
                }
            };

            var stack = new StackPanel();

            // Title
            var titleBlock = new TextBlock
            {
                Text = dialogTitle,
                FontFamily = UiFactory.AppFont,
                FontSize = 15.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = theme.TextPrimary
            };
            stack.Children.Add(titleBlock);

            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontFamily = UiFactory.AppFont,
                    FontSize = 12,
                    Foreground = theme.TextSecondary,
                    Margin = new Thickness(0, 3, 0, 14),
                    TextWrapping = TextWrapping.Wrap
                });
            }
            else
            {
                titleBlock.Margin = new Thickness(0, 0, 0, 12);
            }

            // Name label + input
            stack.Children.Add(new TextBlock
            {
                Text = "Name",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Foreground = theme.TextSecondary,
                Margin = new Thickness(0, 0, 0, 5)
            });

            _nameBox = UiFactory.CreateStyledTextBox(theme, "", 13.5);
            _nameBox.Text = defaultValue ?? string.Empty;
            _nameBox.Height = 36;
            stack.Children.Add(_nameBox);

            // Optional folder picker
            if (folders != null && folders.Count > 0)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = "Save to Folder",
                    FontFamily = UiFactory.AppFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = theme.TextSecondary,
                    Margin = new Thickness(0, 12, 0, 5)
                });

                _folderCombo = new ComboBox
                {
                    FontFamily = UiFactory.AppFont,
                    FontSize = 13,
                    Height = 34,
                    ItemsSource = folders,
                    SelectedItem = !string.IsNullOrEmpty(currentFolder) && folders.Contains(currentFolder)
                        ? currentFolder
                        : folders[0]
                };
                stack.Children.Add(_folderCombo);
            }

            // Buttons row
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 18, 0, 0)
            };

            var cancelBtn = UiFactory.CreatePillButton(
                "Cancel",
                theme.Sidebar,
                theme.TextPrimary,
                theme.Hover,
                new Thickness(14, 7, 14, 7),
                12.5,
                7,
                theme.Border);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };

            var saveBtn = UiFactory.CreatePillButton(
                confirmButtonText,
                theme.AccentSage,
                Brushes.White,
                theme.AccentSage,
                new Thickness(18, 7, 18, 7),
                12.5,
                7);
            saveBtn.Click += (s, e) => Confirm();

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(saveBtn);
            stack.Children.Add(btnRow);

            outer.Child = stack;
            Content = outer;

            outer.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed && !(e.OriginalSource is TextBox))
                {
                    try { DragMove(); } catch { }
                }
            };

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    Confirm();
                }
                else if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    DialogResult = false;
                    Close();
                }
            };

            Loaded += (s, e) =>
            {
                NativeInterop.ApplyWindows11RoundedCorners(new WindowInteropHelper(this).Handle);
                SelectAllName();
            };

            ContentRendered += (s, e) => SelectAllName();
        }

        private void SelectAllName()
        {
            _nameBox.Focus();
            Keyboard.Focus(_nameBox);
            _nameBox.SelectAll();
        }

        private void Confirm()
        {
            EnteredName = (_nameBox.Text ?? string.Empty).Trim();
            SelectedFolder = _folderCombo != null ? _folderCombo.SelectedItem as string : null;
            DialogResult = true;
            Close();
        }
    }
}
