using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kollekcioner.Models;
using Kollekcioner.Services;

namespace Kollekcioner.Windows;

public abstract class WorkspaceWindow : Window
{
    protected readonly DatabaseService Database;
    protected readonly UserAccount User;
    protected readonly MainWindow Home;
    protected readonly StackPanel Page;
    private bool _isOpeningWindow;

    protected WorkspaceWindow(DatabaseService database, UserAccount user, MainWindow home, string title, string breadcrumb, string activeSection)
    {
        Database = database;
        User = user;
        Home = home ?? (MainWindow)this;
        Title = $"Коллекционер — {title}";
        Icon = UiTheme.CoinIcon;
        Width = 1220;
        Height = 790;
        MinWidth = 1000;
        MinHeight = 660;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = UiTheme.Paper;
        Closing += (_, _) =>
        {
            if (this != Home && Home.IsLoaded &&
                !Application.Current.Dispatcher.HasShutdownStarted &&
                !Application.Current.Dispatcher.HasShutdownFinished)
            {
                ShowInTaskbar = false;
                Home.ShowInTaskbar = true;
                Home.Show();
                Home.Activate();
            }
        };

        Page = new StackPanel();
        Content = BuildWorkspaceLayout(title, breadcrumb, activeSection);
        UiTheme.AnimateChildrenIn(Page);
    }

    private UIElement BuildWorkspaceLayout(string title, string breadcrumb, string activeSection)
    {
        var root = new Grid
        {
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new(Color.FromRgb(190, 225, 244), 0),
                    new(Color.FromRgb(255, 218, 179), .34),
                    new(Color.FromRgb(191, 224, 210), .68),
                    new(Color.FromRgb(205, 195, 239), 1)
                },
                45)
        };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(78) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
        var background = UiTheme.AnimatedWorkspaceBackground();
        Grid.SetRowSpan(background, 4);
        root.Children.Add(background);

        var header = new Grid { Background = Brushes.White };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var brand = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(34, 0, 0, 0)
        };
        brand.Children.Add(new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(14),
            Background = UiTheme.Brush("#E7F4FD"),
            Child = UiTheme.Text("◉", 24, true, UiTheme.Accent)
        });
        var brandLabel = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        brandLabel.Children.Add(UiTheme.Text("КОЛЛЕКЦИОНЕР", 13, true));
        brandLabel.Children.Add(UiTheme.Text(title.ToUpperInvariant(), 10, true, UiTheme.Accent));
        brand.Children.Add(brandLabel);
        header.Children.Add(brand);

        var search = UiTheme.TextBox("Найти предмет в коллекции");
        search.VerticalAlignment = VerticalAlignment.Center;
        search.Margin = new Thickness(8, 15, 8, 15);
        search.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(search.Text))
                Open(new CollectionWindow(Database, User, Home, search.Text));
        };
        Grid.SetColumn(search, 1);
        header.Children.Add(search);

        var userInfo = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(18, 0, 34, 0)
        };
        userInfo.Children.Add(UiTheme.Text(User.DisplayName, 13, true));
        userInfo.Children.Add(UiTheme.Text(User.Role, 11, false, UiTheme.Muted));
        Grid.SetColumn(userInfo, 2);
        header.Children.Add(userInfo);
        root.Children.Add(header);

        var navigation = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiTheme.Brush("#E7EDF3"),
            BorderThickness = new Thickness(0, 1, 0, 1),
            Padding = new Thickness(28, 7, 28, 7)
        };
        var tabs = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        AddTopNavigation(tabs, "⌂   Обзор", activeSection == "Обзор", () =>
        {
            Home.Show();
            Home.ShowInTaskbar = true;
            Hide();
            Home.Activate();
        });
        AddTopNavigation(tabs, "▦   Коллекция", activeSection == "Моя коллекция",
            () => Open(new CollectionWindow(Database, User, Home)));
        AddTopNavigation(tabs, "▤   Отчёты", activeSection == "Отчёты и копия",
            () => Open(new ReportsWindow(Database, User, Home)));
        if (User.Role == "Администратор")
            AddTopNavigation(tabs, "⚙   Управление", activeSection == "Управление",
                () => Open(new AdminWindow(Database, User, Home)));
        AddTopNavigation(tabs, "ⓘ   О программе", activeSection == "О программе",
            () => Open(new AboutWindow(Database, User, Home)));
        AddTopNavigation(tabs, "Выход", false, Close);
        navigation.Child = tabs;
        Grid.SetRow(navigation, 1);
        root.Children.Add(navigation);

        var contentHost = new Grid { Margin = new Thickness(42, 24, 42, 24) };
        var scroll = new ScrollViewer
        {
            Content = Page,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(4)
        };
        contentHost.Children.Add(scroll);
        Grid.SetRow(contentHost, 2);
        root.Children.Add(contentHost);

        var footer = new Grid { Background = Brushes.White };
        var footerLabel = UiTheme.Text("КОЛЛЕКЦИОНЕР   /   " + breadcrumb.ToUpperInvariant(), 10, true, UiTheme.Muted);
        footerLabel.Margin = new Thickness(34, 0, 0, 0);
        footer.Children.Add(footerLabel);
        var status = UiTheme.Text("●   ДАННЫЕ СОХРАНЯЮТСЯ ЛОКАЛЬНО", 9, true, UiTheme.Brush("#258569"));
        status.HorizontalAlignment = HorizontalAlignment.Right;
        status.Margin = new Thickness(0, 0, 34, 0);
        footer.Children.Add(status);
        Grid.SetRow(footer, 3);
        root.Children.Add(footer);

        return root;
    }

    private void AddTopNavigation(Panel panel, string label, bool isActive, Action action)
    {
        var button = UiTheme.WorkspaceButton(
            label,
            (_, _) =>
            {
                if (!isActive)
                    action();
            },
            isActive);
        button.Margin = new Thickness(4, 0, 4, 0);
        button.Padding = new Thickness(15, 10, 15, 10);
        if (isActive)
        {
            button.Background = UiTheme.Brush("#E8F4FD");
            button.Foreground = UiTheme.Brush("#146DAE");
            button.BorderBrush = UiTheme.Brush("#D1E8F8");
        }
        else
        {
            button.Background = Brushes.Transparent;
            button.BorderBrush = Brushes.Transparent;
        }
        panel.Children.Add(button);
    }

    protected void Open(Window next)
    {
        if (_isOpeningWindow || !IsVisible)
            return;

        _isOpeningWindow = true;
        next.ShowInTaskbar = false;
        try
        {
            next.Show();
            ShowInTaskbar = false;
            Hide();
            next.ShowInTaskbar = true;
            next.Activate();
        }
        catch
        {
            next.Close();
            ShowInTaskbar = true;
            Show();
            throw;
        }
        finally
        {
            _isOpeningWindow = false;
        }
    }

    protected static TextBlock Heading(string title, string subtitle = "") =>
        UiTheme.Text(string.IsNullOrWhiteSpace(subtitle) ? title : $"{title}\n{subtitle}", 24, true);

    protected static Border SectionHeading(string title, string subtitle)
    {
        var text = new StackPanel();
        text.Children.Add(UiTheme.Text(title, 25, true));
        text.Children.Add(UiTheme.Text(subtitle, 13, false, UiTheme.Muted));
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(new Border
        {
            Background = UiTheme.Accent,
            CornerRadius = new CornerRadius(3),
            Margin = new Thickness(0, 3, 16, 3)
        });
        Grid.SetColumn(text, 1);
        layout.Children.Add(text);
        var heading = UiTheme.WorkspaceCard(layout, new Thickness(6, 4, 6, 8));
        heading.Padding = new Thickness(18, 15, 18, 15);
        return heading;
    }

    protected static DataGrid GridFor<T>(IEnumerable<T> rows)
    {
        var grid = new DataGrid
        {
            ItemsSource = rows,
            AutoGenerateColumns = true,
            IsReadOnly = true,
            CanUserSortColumns = true,
            CanUserAddRows = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            RowBackground = Brushes.White,
            AlternatingRowBackground = UiTheme.Paper,
            BorderBrush = Brushes.Transparent,
            RowHeight = 42,
            FontSize = 13,
            ColumnHeaderStyle = new Style(typeof(DataGridColumnHeader))
            {
                Setters =
                {
                    new Setter(Control.BackgroundProperty, UiTheme.Brush("#EAF3FA")),
                    new Setter(Control.ForegroundProperty, UiTheme.Ink),
                    new Setter(Control.PaddingProperty, new Thickness(12, 10, 12, 10)),
                    new Setter(Control.FontWeightProperty, FontWeights.Bold)
                }
            },
            RowStyle = new Style(typeof(DataGridRow))
            {
                Setters =
                {
                    new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)),
                    new Setter(Control.BorderBrushProperty, UiTheme.Brush("#EDF1F5")),
                    new Setter(Control.PaddingProperty, new Thickness(4, 2, 4, 2))
                },
                Triggers =
                {
                    new Trigger
                    {
                        Property = DataGridRow.IsSelectedProperty,
                        Value = true,
                        Setters =
                        {
                            new Setter(Control.BackgroundProperty, UiTheme.Brush("#D8EDFC")),
                            new Setter(Control.ForegroundProperty, UiTheme.Ink)
                        }
                    }
                }
            },
            Margin = new Thickness(4, 10, 4, 10),
            MinHeight = 260,
            MaxHeight = 490
        };
        return grid;
    }
}
