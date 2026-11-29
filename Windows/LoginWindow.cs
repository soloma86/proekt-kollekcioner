using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Kollekcioner.Models;
using Kollekcioner.Services;

namespace Kollekcioner.Windows;

public sealed class LoginWindow : Window
{
    private readonly DatabaseService _database;
    private readonly TextBox _login;
    private readonly PasswordBox _password;
    private readonly Button _languageButton;
    private readonly InputLanguageManager _inputLanguageManager;
    private CultureInfo _inputCulture;
    private bool _isFullscreen = true;

    public UserAccount? AuthenticatedUser { get; private set; }

    public LoginWindow(DatabaseService database)
    {
        _database = database;
        Title = "Коллекционер — вход";
        Icon = UiTheme.CoinIcon;
        Width = 1000;
        Height = 720;
        MinWidth = 820;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        WindowState = WindowState.Maximized;
        Background = UiTheme.Navy;

        var root = new Grid { ClipToBounds = true };
        root.Children.Add(new Border
        {
            Background = new LinearGradientBrush(
                Color.FromRgb(10, 28, 48), Color.FromRgb(27, 73, 105), 45)
        });

        var wallpaper = UiTheme.CollectionWallpaper();
        wallpaper.Width = 680;
        wallpaper.Height = 720;
        wallpaper.Opacity = .48;
        wallpaper.HorizontalAlignment = HorizontalAlignment.Center;
        wallpaper.VerticalAlignment = VerticalAlignment.Center;
        root.Children.Add(wallpaper);

        root.Children.Add(new Border
        {
            Background = new LinearGradientBrush(
                Color.FromArgb(78, 8, 24, 42), Color.FromArgb(145, 8, 24, 42), 0)
        });

        var loginPanel = new StackPanel();
        loginPanel.Children.Add(UiTheme.Text("КОЛЛЕКЦИОНЕР", 12, true, UiTheme.Accent));
        loginPanel.Children.Add(UiTheme.Text("Вход в систему", 28, true));
        loginPanel.Children.Add(UiTheme.Text("Войдите, чтобы управлять своей коллекцией.", 13, false, UiTheme.Muted));
        loginPanel.Children.Add(new Border
        {
            Height = 1,
            Background = UiTheme.Line,
            Margin = new Thickness(0, 20, 0, 18)
        });
        loginPanel.Children.Add(UiTheme.Text("Логин", 12, true));
        _login = UiTheme.TextBox("Введите логин");
        _login.Margin = new Thickness(0, 6, 0, 16);
        loginPanel.Children.Add(_login);
        loginPanel.Children.Add(UiTheme.Text("Пароль", 12, true));
        _password = new PasswordBox
        {
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 6, 0, 16),
            BorderBrush = UiTheme.Line,
            FontSize = 14
        };
        loginPanel.Children.Add(_password);
        loginPanel.Children.Add(UiTheme.Button("Войти", Login, true));

        var card = new Border
        {
            Width = 440,
            Padding = new Thickness(36),
            Background = Brushes.White,
            CornerRadius = new CornerRadius(18),
            Child = loginPanel,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        root.Children.Add(card);

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 18, 18, 0)
        };
        _inputLanguageManager = InputLanguageManager.Current;
        _inputCulture = GetInitialInputCulture();
        _languageButton = WindowControlButton(InputLanguageLabel, ToggleInputLanguage, 92);
        _languageButton.ToolTip = InputLanguageTooltip;
        controls.Children.Add(_languageButton);
        controls.Children.Add(WindowControlButton("Выход", (_, _) => Close(), 84));
        root.Children.Add(controls);

        Content = root;
        _inputLanguageManager.InputLanguageChanged += OnInputLanguageChanged;
        Closed += (_, _) => _inputLanguageManager.InputLanguageChanged -= OnInputLanguageChanged;
        PreviewKeyDown += HandleWindowKey;
        Loaded += (_, _) => _login.Focus();
        _password.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                Login(this, new RoutedEventArgs());
        };
    }

    private Button WindowControlButton(string label, RoutedEventHandler onClick, double minWidth = 0)
    {
        var button = new Button
        {
            Content = label,
            MinWidth = minWidth,
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(6, 0, 0, 0),
            Background = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
            Foreground = UiTheme.Ink,
            BorderThickness = new Thickness(0),
            FontSize = 13,
            Cursor = Cursors.Hand
        };
        button.Click += onClick;
        return button;
    }

    private void HandleWindowKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            ToggleFullscreen(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _isFullscreen)
        {
            ToggleFullscreen(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private static CultureInfo GetInitialInputCulture()
    {
        var current = InputLanguageManager.Current.CurrentInputLanguage;
        if (IsRussian(current) || IsEnglish(current))
            return current;

        return FindInputCulture("ru") ?? FindInputCulture("en") ?? current;
    }

    private void OnInputLanguageChanged(object sender, InputLanguageEventArgs e)
    {
        _inputCulture = e.NewLanguage;
        _languageButton.Content = InputLanguageLabel;
        _languageButton.ToolTip = InputLanguageTooltip;
    }

    private static CultureInfo? FindInputCulture(string language)
    {
        return InputLanguageManager.Current.AvailableInputLanguages
            .Cast<CultureInfo>()
            .FirstOrDefault(culture => culture.TwoLetterISOLanguageName.Equals(language, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsRussian(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase);

    private static bool IsEnglish(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName.Equals("en", StringComparison.OrdinalIgnoreCase);

    private string InputLanguageLabel => $"⌨  {_inputCulture.TwoLetterISOLanguageName.ToUpperInvariant()}";

    private string InputLanguageTooltip => IsRussian(_inputCulture)
        ? "Текущая раскладка — русская. Нажмите, чтобы переключить на английскую."
        : IsEnglish(_inputCulture)
            ? "Текущая раскладка — английская. Нажмите, чтобы переключить на русскую."
            : "Текущая раскладка клавиатуры. Нажмите, чтобы переключить RU/EN.";

    private void ToggleInputLanguage(object sender, RoutedEventArgs e)
    {
        var target = IsRussian(_inputCulture) ? FindInputCulture("en") : FindInputCulture("ru");
        if (target is null)
        {
            var missingLanguage = IsRussian(_inputCulture) ? "английская" : "русская";
            MessageBox.Show(
                $"В Windows не найдена {missingLanguage} раскладка клавиатуры. Добавьте её в настройках языка Windows.",
                "Раскладка недоступна",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        _inputCulture = target;
        _inputLanguageManager.CurrentInputLanguage = target;
        _languageButton.Content = InputLanguageLabel;
        _languageButton.ToolTip = InputLanguageTooltip;
    }

    private void ToggleFullscreen(object sender, RoutedEventArgs e)
    {
        if (_isFullscreen)
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = 1000;
            Height = 720;
            _isFullscreen = false;
        }
        else
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            _isFullscreen = true;
        }
    }

    private void Login(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrWhiteSpace(_password.Password))
        {
            MessageBox.Show("Введите логин и пароль.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        AuthenticatedUser = _database.Authenticate(_login.Text, _password.Password);
        if (AuthenticatedUser is null)
        {
            MessageBox.Show("Проверьте логин и пароль.", "Не удалось войти", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _database.Log(AuthenticatedUser.Id, "Вход", "Пользователь вошёл в приложение");
        DialogResult = true;
    }
}
