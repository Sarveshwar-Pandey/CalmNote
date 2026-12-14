using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CalmNote.Services;

namespace CalmNote.UI
{
    /// <summary>
    /// Landing view for the Notes tab: two large, minimal, soothing Notion-inspired icon cards
    /// — one for Text Notes and one for Voice Notes.
    /// </summary>
    public class NotesHomeView : UserControl
    {
        private readonly StorageService _storage;
        private readonly Action _onOpenText;
        private readonly Action _onOpenVoice;
        private ThemePalette _theme;

        public NotesHomeView(StorageService storage, ThemePalette theme, Action onOpenText, Action onOpenVoice)
        {
            _storage = storage;
            _theme = theme;
            _onOpenText = onOpenText;
            _onOpenVoice = onOpenVoice;

            BuildUi();
        }

        public void ApplyTheme(ThemePalette theme)
        {
            _theme = theme;
            BuildUi();
        }

        public void RefreshCounts()
        {
            BuildUi();
        }

        private void BuildUi()
        {
            var root = new Grid
            {
                Background = _theme.Canvas,
                Margin = new Thickness(28, 22, 28, 26)
            };

            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Subtle Notion-like greeting header
            var header = new StackPanel { Margin = new Thickness(0, 4, 0, 22) };
            header.Children.Add(new TextBlock
            {
                Text = "Notes",
                FontFamily = UiFactory.AppFont,
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary
            });
            header.Children.Add(new TextBlock
            {
                Text = "Choose a space to capture your thoughts in text or voice.",
                FontFamily = UiFactory.AppFont,
                FontSize = 13,
                Foreground = _theme.TextSecondary,
                Margin = new Thickness(0, 4, 0, 0)
            });
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // Two large tactile icon cards
            var cardsGrid = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 680,
                Height = 290
            };
            cardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            cardsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int textFolders = _storage.GetFolders(false).Count;
            int textCount = _storage.GetTotalItemCount(false);
            string textMeta = string.Format("{0} {1}  •  {2} {3}",
                textFolders, textFolders == 1 ? "folder" : "folders",
                textCount, textCount == 1 ? "note" : "notes");

            int voiceFolders = _storage.GetFolders(true).Count;
            int voiceCount = _storage.GetTotalItemCount(true);
            string voiceMeta = string.Format("{0} {1}  •  {2} {3}",
                voiceFolders, voiceFolders == 1 ? "folder" : "folders",
                voiceCount, voiceCount == 1 ? "recording" : "recordings");

            var textCard = BuildLargeCard(
                "Text Notes",
                "Write clean, organized notes inside custom subfolders.",
                textMeta,
                UiFactory.IconDocument,
                _theme.AccentSlate,
                _theme.AccentSlateSoft,
                _onOpenText);
            Grid.SetColumn(textCard, 0);
            cardsGrid.Children.Add(textCard);

            var voiceCard = BuildLargeCard(
                "Voice Notes",
                "Record clear audio with pause, resume & folders.",
                voiceMeta,
                UiFactory.IconMic,
                _theme.AccentSage,
                _theme.AccentSageSoft,
                _onOpenVoice);
            Grid.SetColumn(voiceCard, 2);
            cardsGrid.Children.Add(voiceCard);

            Grid.SetRow(cardsGrid, 1);
            root.Children.Add(cardsGrid);

            // Subtle tip footer
            var tip = new TextBlock
            {
                Text = "Tip: Press Ctrl + Shift + Space anytime to pop CalmNote on top of any screen.",
                FontFamily = UiFactory.AppFont,
                FontSize = 11.5,
                Foreground = _theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            };
            Grid.SetRow(tip, 2);
            root.Children.Add(tip);

            Content = root;
        }

        private Border BuildLargeCard(
            string title,
            string description,
            string metaText,
            string iconPath,
            SolidColorBrush accent,
            SolidColorBrush accentSoft,
            Action onClick)
        {
            var card = new Border
            {
                Background = _theme.Card,
                BorderBrush = _theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(24, 28, 24, 24),
                Cursor = Cursors.Hand
            };

            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Large circular icon badge
            var iconBadge = new Border
            {
                Width = 92,
                Height = 92,
                CornerRadius = new CornerRadius(46),
                Background = accentSoft,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20),
                Child = UiFactory.CreateIcon(iconPath, 46, accent, 1.65)
            };
            stack.Children.Add(iconBadge);

            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = UiFactory.AppFont,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = _theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            stack.Children.Add(new TextBlock
            {
                Text = description,
                FontFamily = UiFactory.AppFont,
                FontSize = 12.5,
                Foreground = _theme.TextSecondary,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 16),
                MaxWidth = 230
            });

            var metaPill = new Border
            {
                Background = _theme.Sidebar,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(11, 4, 11, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock
                {
                    Text = metaText,
                    FontFamily = UiFactory.AppFont,
                    FontSize = 11.5,
                    Foreground = _theme.TextSecondary
                }
            };
            stack.Children.Add(metaPill);

            card.Child = stack;

            card.MouseEnter += (s, e) =>
            {
                card.BorderBrush = accent;
                card.Background = _theme.Hover;
            };
            card.MouseLeave += (s, e) =>
            {
                card.BorderBrush = _theme.Border;
                card.Background = _theme.Card;
            };
            card.MouseLeftButtonUp += (s, e) =>
            {
                if (onClick != null) onClick();
            };

            return card;
        }
    }
}
