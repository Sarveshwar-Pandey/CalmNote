using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CalmNote.UI
{
    public class ThemePalette
    {
        public bool IsDark { get; set; }
        public SolidColorBrush Canvas { get; set; }
        public SolidColorBrush Sidebar { get; set; }
        public SolidColorBrush Card { get; set; }
        public SolidColorBrush Hover { get; set; }
        public SolidColorBrush Selected { get; set; }
        public SolidColorBrush Border { get; set; }
        public SolidColorBrush TextPrimary { get; set; }
        public SolidColorBrush TextSecondary { get; set; }
        public SolidColorBrush TextMuted { get; set; }
        public SolidColorBrush InputBg { get; set; }

        public SolidColorBrush AccentSage { get; set; }
        public SolidColorBrush AccentSageSoft { get; set; }
        public SolidColorBrush AccentSlate { get; set; }
        public SolidColorBrush AccentSlateSoft { get; set; }
        public SolidColorBrush AccentTerra { get; set; }
        public SolidColorBrush AccentTerraSoft { get; set; }
        public SolidColorBrush AccentAmber { get; set; }
        public SolidColorBrush AccentAmberSoft { get; set; }

        public static SolidColorBrush Brush(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFrom(hex);
            b.Freeze();
            return b;
        }

        public static ThemePalette CreateLight()
        {
            return new ThemePalette
            {
                IsDark = false,
                Canvas = Brush("#FBFBF9"),
                Sidebar = Brush("#F3F2EE"),
                Card = Brush("#FFFFFF"),
                Hover = Brush("#EBEAE4"),
                Selected = Brush("#E3E1D8"),
                Border = Brush("#E5E3DC"),
                TextPrimary = Brush("#37352F"),
                TextSecondary = Brush("#787774"),
                TextMuted = Brush("#9F9E9A"),
                InputBg = Brush("#FFFFFF"),

                AccentSage = Brush("#477861"),
                AccentSageSoft = Brush("#E8F2EC"),
                AccentSlate = Brush("#496D94"),
                AccentSlateSoft = Brush("#E8EFF6"),
                AccentTerra = Brush("#C4554D"),
                AccentTerraSoft = Brush("#FBECEB"),
                AccentAmber = Brush("#B3782E"),
                AccentAmberSoft = Brush("#F8F0E3")
            };
        }

        public static ThemePalette CreateDark()
        {
            return new ThemePalette
            {
                IsDark = true,
                Canvas = Brush("#191919"),
                Sidebar = Brush("#202020"),
                Card = Brush("#252525"),
                Hover = Brush("#2F2F2F"),
                Selected = Brush("#383838"),
                Border = Brush("#333333"),
                TextPrimary = Brush("#E3E2DF"),
                TextSecondary = Brush("#9B9A97"),
                TextMuted = Brush("#6E6D6A"),
                InputBg = Brush("#1E1E1E"),

                AccentSage = Brush("#5E9A7D"),
                AccentSageSoft = Brush("#1D2E25"),
                AccentSlate = Brush("#6A95C4"),
                AccentSlateSoft = Brush("#1C2733"),
                AccentTerra = Brush("#E06C64"),
                AccentTerraSoft = Brush("#33201F"),
                AccentAmber = Brush("#D4984A"),
                AccentAmberSoft = Brush("#302619")
            };
        }
    }

    public static class UiFactory
    {
        public static readonly FontFamily AppFont = new FontFamily("Segoe UI Variable Text, Segoe UI, Arial");

        // Crisp minimal vector icons (24x24 viewbox)
        public const string IconDocument = "M6,2 L14,2 L20,8 L20,20 C20,21.1 19.1,22 18,22 L6,22 C4.9,22 4,21.1 4,20 L4,4 C4,2.9 4.9,2 6,2 Z M13,3.5 L13,9 L18.5,9 M8,13 L16,13 M8,17 L13,17";
        public const string IconMic = "M12,2 C10.34,2 9,3.34 9,5 L9,11 C9,12.66 10.34,14 12,14 C13.66,14 15,12.66 15,11 L15,5 C15,3.34 13.66,2 12,2 Z M5,11 C5,14.87 8.13,18 12,18 C15.87,18 19,14.87 19,11 M12,18 L12,22 M8,22 L16,22";
        public const string IconFolder = "M3,6 C3,4.9 3.9,4 5,4 L9.5,4 L11.5,6.5 L19,6.5 C20.1,6.5 21,7.4 21,8.5 L21,18 C21,19.1 20.1,20 19,20 L5,20 C3.9,20 3,19.1 3,18 Z";
        public const string IconClock = "M12,2 C6.48,2 2,6.48 2,12 C2,17.52 6.48,22 12,22 C17.52,22 22,17.52 22,12 C22,6.48 17.52,2 12,2 Z M12,6.5 L12,12 L16,14";
        public const string IconBell = "M18,16 L18,11 C18,7.93 16.36,5.36 13.5,4.68 L13.5,4 C13.5,3.17 12.83,2.5 12,2.5 C11.17,2.5 10.5,3.17 10.5,4 L10.5,4.68 C7.63,5.36 6,7.92 6,11 L6,16 L4,18 L4,19 L20,19 L20,18 Z M10,20 C10,21.1 10.9,22 12,22 C13.1,22 14,21.1 14,20";
        public const string IconPin = "M16,3 L21,8 L18.5,10.5 L15,9 L11,13 L12.5,16.5 L10,19 L6.5,15.5 L3,19 L6.5,12.5 L3,9 L5.5,6.5 L9,8 L13,4 L11.5,0.5 Z";
        public const string IconPlus = "M12,5 L12,19 M5,12 L19,12";
        public const string IconEdit = "M4,20 L8,19 L19,8 L16,5 L5,16 Z M14.5,6.5 L17.5,9.5";
        public const string IconTrash = "M4,7 L20,7 M10,11 L10,17 M14,11 L14,17 M6,7 L7,20 C7,20.6 7.4,21 8,21 L16,21 C16.6,21 17,20.6 17,20 L18,7 M9,7 L9,4 L15,4 L15,7";
        public const string IconBack = "M15,18 L9,12 L15,6";
        public const string IconPlay = "M7,5 L19,12 L7,19 Z";
        public const string IconPause = "M7,5 L10,5 L10,19 L7,19 Z M14,5 L17,5 L17,19 L14,19 Z";
        public const string IconCheck = "M5,13 L9,17 L19,7";
        public const string IconSunMoon = "M12,3 C7.03,3 3,7.03 3,12 C3,16.97 7.03,21 12,21 C16.97,21 21,16.97 21,12 C21,11.5 20.95,11 20.87,10.52 C19.86,12.01 18.15,13 16.2,13 C13.11,13 10.6,10.49 10.6,7.4 C10.6,5.55 11.49,3.91 12.87,2.89 C12.58,2.96 12.29,3 12,3 Z";

        public static Viewbox CreateIcon(string pathData, double size, Brush stroke, double strokeThickness = 1.7, bool filled = false)
        {
            var path = new Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = filled ? null : stroke,
                Fill = filled ? stroke : Brushes.Transparent,
                StrokeThickness = strokeThickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 24,
                Height = 24
            };
            return new Viewbox
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Child = path
            };
        }

        public static Button CreatePillButton(string text, Brush bg, Brush fg, Brush hoverBg, Thickness padding, double fontSize = 12.5, double radius = 7, Brush borderBrush = null)
        {
            var btn = new Button
            {
                Content = text,
                FontFamily = AppFont,
                FontSize = fontSize,
                FontWeight = FontWeights.Medium,
                Foreground = fg,
                Background = bg,
                BorderBrush = borderBrush ?? Brushes.Transparent,
                BorderThickness = borderBrush != null ? new Thickness(1) : new Thickness(0),
                Padding = padding,
                Cursor = System.Windows.Input.Cursors.Hand,
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "bd";
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;

            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
            template.Triggers.Add(hoverTrigger);

            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "bd"));
            template.Triggers.Add(disabledTrigger);

            btn.Template = template;
            return btn;
        }

        public static Button CreateIconButton(string pathData, double iconSize, Brush iconColor, Brush hoverBg, string tooltip = null, double buttonSize = 28, bool filled = false)
        {
            var btn = new Button
            {
                Width = buttonSize,
                Height = buttonSize,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = tooltip,
                FocusVisualStyle = null,
                Content = CreateIcon(pathData, iconSize, iconColor, 1.7, filled)
            };

            var template = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));

            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);

            template.VisualTree = bd;

            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
            template.Triggers.Add(hoverTrigger);

            btn.Template = template;
            return btn;
        }

        public static TextBox CreateStyledTextBox(ThemePalette theme, string placeholderText = "", double fontSize = 13)
        {
            var tb = new TextBox
            {
                FontFamily = AppFont,
                FontSize = fontSize,
                Foreground = theme.TextPrimary,
                CaretBrush = theme.TextPrimary,
                Background = theme.InputBg,
                BorderBrush = theme.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                VerticalContentAlignment = VerticalAlignment.Center,
                Tag = placeholderText
            };

            // Rounded border template
            var template = new ControlTemplate(typeof(TextBox));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(TextBox.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(TextBox.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(TextBox.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));

            var sv = new FrameworkElementFactory(typeof(ScrollViewer));
            sv.Name = "PART_ContentHost";
            sv.SetValue(ScrollViewer.MarginProperty, new Thickness(0));
            bd.AppendChild(sv);

            template.VisualTree = bd;

            var focusTrigger = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
            focusTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, theme.AccentSlate, "bd"));
            template.Triggers.Add(focusTrigger);

            tb.Template = template;
            return tb;
        }
    }
}
