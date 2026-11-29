using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Kollekcioner.Windows;

internal static class UiTheme
{
    public static readonly Brush Ink = Brush("#172D46");
    public static readonly Brush Muted = Brush("#71869B");
    public static readonly Brush Accent = Brush("#1686D9");
    public static readonly Brush Paper = Brush("#F2F7FC");
    public static readonly Brush Line = Brush("#DCE7F1");
    public static readonly Brush Navy = Brush("#10243B");
    public static readonly Brush Cyan = Brush("#46C8F5");
    public static ImageSource CoinIcon { get; } =
        BitmapFrame.Create(new Uri("pack://application:,,,/Assets/coin.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

    public static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

    public static TextBlock Text(string text, double size = 14, bool bold = false, Brush? color = null) =>
        new() { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = color ?? Ink, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    public static Button Button(string label, RoutedEventHandler onClick, bool primary = false)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(14, 9, 14, 9),
            Margin = new Thickness(4),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            Foreground = primary ? Brushes.White : Ink,
            Background = primary ? Accent : Brushes.White,
            BorderBrush = primary ? Accent : Line,
            BorderThickness = new Thickness(1),
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new TranslateTransform()
        };
        var style = new Style(typeof(Button));
        var pressed = new Trigger { Property = System.Windows.Controls.Button.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, .82));
        style.Triggers.Add(pressed);
        button.Style = style;
        button.MouseEnter += (_, _) => AnimateButton(button, -1);
        button.MouseLeave += (_, _) => AnimateButton(button, 0);
        button.Click += onClick;
        return button;
    }

    public static Button WorkspaceButton(string label, RoutedEventHandler onClick, bool primary = false)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(16, 10, 16, 10),
            Margin = new Thickness(4),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            Foreground = primary ? Brushes.White : Ink,
            Background = primary ? Brush("#1769AA") : Brushes.White,
            BorderBrush = primary ? Brush("#1769AA") : Brush("#D8E4EF"),
            BorderThickness = new Thickness(1),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(.5, .5)
        };
        button.RenderTransform = new TranslateTransform();
        button.PreviewMouseLeftButtonDown += (_, _) => AnimateButton(button, 1);
        button.PreviewMouseLeftButtonUp += (_, _) => AnimateButton(button, button.IsMouseOver ? -1 : 0);

        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.Name = "ButtonSurface";
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        content.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        content.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        content.SetValue(ContentPresenter.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border.AppendChild(content);
        template.VisualTree = border;

        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        var pressed = new Trigger { Property = System.Windows.Controls.Button.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, .72));
        style.Triggers.Add(pressed);
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .48));
        style.Triggers.Add(disabled);
        button.Style = style;
        button.MouseEnter += (_, _) => AnimateButton(button, -1);
        button.MouseLeave += (_, _) => AnimateButton(button, 0);
        button.Click += onClick;
        return button;
    }

    private static void AnimateButton(Button button, double offset)
    {
        if (button.RenderTransform is not TranslateTransform translateTransform)
            return;

        var duration = TimeSpan.FromMilliseconds(120);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        translateTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(offset, duration) { EasingFunction = easing });
    }

    public static void AnimateChildrenIn(StackPanel panel)
    {
        panel.Loaded += (_, _) =>
        {
            for (var index = 0; index < panel.Children.Count; index++)
            {
                var child = panel.Children[index];
                child.Opacity = 0;
                var slide = new TranslateTransform(0, 14);
                child.RenderTransform = slide;
                var start = TimeSpan.FromMilliseconds(index * 35);
                child.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240))
                {
                    BeginTime = start,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
                slide.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(240))
                    {
                        BeginTime = start,
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
            }
        };
    }

    public static TextBox TextBox(string placeholder = "")
    {
        var box = new TextBox
        {
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(4),
            FontSize = 14,
            BorderBrush = Line,
            Background = Brushes.White,
            Foreground = Ink,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        if (!string.IsNullOrEmpty(placeholder)) box.ToolTip = placeholder;
        return box;
    }

    public static Border Card(UIElement child, Thickness? margin = null)
    {
        return new Border
        {
            Background = Brushes.White,
            BorderBrush = Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18),
            Margin = margin ?? new Thickness(6),
            Child = child
        };
    }

    public static Border WorkspaceCard(UIElement child, Thickness? margin = null)
    {
        var card = Card(child, margin);
        card.CornerRadius = new CornerRadius(18);
        card.BorderBrush = Brush("#E4EBF3");
        card.Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            Color = Color.FromRgb(28, 54, 80),
            Opacity = .07,
            BlurRadius = 16,
            ShadowDepth = 2
        };
        return card;
    }

    public static Viewbox CollectionWallpaper()
    {
        var canvas = new Canvas { Width = 420, Height = 560 };
        var record = new System.Windows.Shapes.Ellipse
        {
            Width = 260,
            Height = 260,
            Fill = Brush("#162E49"),
            Stroke = Brush("#72A9C9"),
            StrokeThickness = 2,
            Opacity = .2
        };
        Canvas.SetLeft(record, 128);
        Canvas.SetTop(record, 72);
        canvas.Children.Add(record);
        foreach (var diameter in new[] { 214d, 164d, 110d, 38d })
        {
            var ring = new System.Windows.Shapes.Ellipse
            {
                Width = diameter,
                Height = diameter,
                Stroke = Brush("#72A9C9"),
                StrokeThickness = 1.5,
                Opacity = .2
            };
            Canvas.SetLeft(ring, 128 + (260 - diameter) / 2);
            Canvas.SetTop(ring, 72 + (260 - diameter) / 2);
            canvas.Children.Add(ring);
        }

        var coin = new System.Windows.Shapes.Ellipse
        {
            Width = 132,
            Height = 132,
            Fill = Brush("#D8B85A"),
            Stroke = Brush("#F0D98C"),
            StrokeThickness = 5,
            Opacity = .25
        };
        Canvas.SetLeft(coin, 34);
        Canvas.SetTop(coin, 304);
        canvas.Children.Add(coin);
        var coinInner = new System.Windows.Shapes.Ellipse
        {
            Width = 104,
            Height = 104,
            Stroke = Brush("#F0D98C"),
            StrokeThickness = 2,
            Opacity = .35
        };
        Canvas.SetLeft(coinInner, 48);
        Canvas.SetTop(coinInner, 318);
        canvas.Children.Add(coinInner);
        var coinMark = new TextBlock
        {
            Text = "C",
            Width = 132,
            Height = 132,
            FontSize = 58,
            FontWeight = FontWeights.Light,
            Foreground = Brush("#F0D98C"),
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = .4
        };
        Canvas.SetLeft(coinMark, 34);
        Canvas.SetTop(coinMark, 304);
        canvas.Children.Add(coinMark);

        var stamp = new Border
        {
            Width = 126,
            Height = 100,
            BorderBrush = Brush("#72A9C9"),
            BorderThickness = new Thickness(3),
            Background = Brush("#72A9C9"),
            Opacity = .18,
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new RotateTransform(-12),
            Child = new Border
            {
                Margin = new Thickness(8),
                BorderBrush = Brush("#D9EDF7"),
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock
                {
                    Text = "✦",
                    FontSize = 48,
                    Foreground = Brush("#D9EDF7"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            }
        };
        Canvas.SetLeft(stamp, 260);
        Canvas.SetTop(stamp, 390);
        canvas.Children.Add(stamp);

        return new Viewbox { Child = canvas, Stretch = Stretch.Uniform, IsHitTestVisible = false };
    }

    public static Canvas AnimatedWorkspaceBackground()
    {
        var canvas = new Canvas
        {
            IsHitTestVisible = false,
            ClipToBounds = true,
            RenderTransform = new TranslateTransform()
        };
        var orbs = new (double Left, double Top, double Size, Color Color)[]
        {
            (700, 70, 480, Color.FromRgb(55, 152, 232)),
            (-220, 300, 460, Color.FromRgb(34, 194, 157)),
            (860, 480, 420, Color.FromRgb(255, 154, 62)),
            (390, -220, 520, Color.FromRgb(157, 106, 220)),
            (300, 390, 270, Color.FromRgb(255, 112, 145))
        };
        foreach (var orb in orbs)
        {
            var glow = new System.Windows.Shapes.Ellipse
            {
                Width = orb.Size,
                Height = orb.Size,
                Fill = new RadialGradientBrush(new GradientStopCollection
                {
                    new(Color.FromArgb(28, orb.Color.R, orb.Color.G, orb.Color.B), 0),
                    new(Color.FromArgb(0, orb.Color.R, orb.Color.G, orb.Color.B), 1)
                })
            };
            Canvas.SetLeft(glow, orb.Left);
            Canvas.SetTop(glow, orb.Top);
            canvas.Children.Add(glow);
        }
        if (canvas.RenderTransform is TranslateTransform drift)
            drift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -14, TimeSpan.FromSeconds(14))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            });
        return canvas;
    }

    public static Viewbox NetworkGraphic()
    {
        var canvas = new Canvas { Width = 420, Height = 560 };
        var points = new[]
        {
            new Point(32, 90), new Point(145, 35), new Point(265, 105), new Point(370, 45),
            new Point(95, 220), new Point(210, 185), new Point(340, 250), new Point(45, 360),
            new Point(175, 330), new Point(285, 405), new Point(390, 350), new Point(140, 500)
        };
        var links = new (int A, int B)[]
        {
            (0,1),(0,4),(1,2),(2,3),(2,5),(3,6),(4,5),(4,7),(4,8),
            (5,6),(5,8),(6,9),(6,10),(7,8),(8,9),(8,11),(9,10),(9,11)
        };
        foreach (var (a, b) in links)
        {
            var line = new System.Windows.Shapes.Line
            {
                X1 = points[a].X, Y1 = points[a].Y,
                X2 = points[b].X, Y2 = points[b].Y,
                Stroke = new SolidColorBrush(Color.FromArgb(85, 70, 199, 245)),
                StrokeThickness = 1.2
            };
            canvas.Children.Add(line);
        }
        for (var i = 0; i < points.Length; i++)
        {
            var size = i % 3 == 0 ? 11 : 7;
            var node = new System.Windows.Shapes.Ellipse
            {
                Width = size,
                Height = size,
                Fill = i % 3 == 0 ? Cyan : Brushes.White,
                Stroke = new SolidColorBrush(Color.FromArgb(120, 70, 199, 245)),
                StrokeThickness = 1.5,
                Opacity = .72
            };
            Canvas.SetLeft(node, points[i].X - size / 2);
            Canvas.SetTop(node, points[i].Y - size / 2);
            if (i % 3 == 0)
                node.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(.5, .85, TimeSpan.FromSeconds(3.2))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromMilliseconds(i * 110)
            });
            canvas.Children.Add(node);
        }
        return new Viewbox { Child = canvas, Stretch = Stretch.Uniform, IsHitTestVisible = false };
    }

    public static void FadeIn(UIElement element)
    {
        element.Opacity = 0;
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(450)));
    }
}
