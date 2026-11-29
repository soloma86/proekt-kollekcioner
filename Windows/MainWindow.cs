using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using Kollekcioner.Models;
using Kollekcioner.Services;

namespace Kollekcioner.Windows;

public sealed class MainWindow : WorkspaceWindow
{
    private readonly DataGrid _recent;
    private readonly TextBlock _itemCount;
    private readonly TextBlock _collectionValue;
    private readonly TextBlock _collectionChange;
    private readonly TextBlock _collectionChangeNote;

    public MainWindow(DatabaseService database, UserAccount user) : base(database, user, null!, "Обзор", "Главная / Обзор", "Обзор")
    {
        var items = database.GetItems(user.Role == "Администратор" ? null : user.Id);
        var total = items.Sum(x => x.EstimatedValue);
        var spent = items.Sum(x => x.PurchasePrice);
        Page.Children.Add(SectionHeading("Обзор коллекции", $"Добро пожаловать, {user.DisplayName}. Вот что происходит с вашей коллекцией."));

        var heroContent = new Grid();
        heroContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heroContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(.7, GridUnitType.Star) });
        var intro = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 8, 20, 8) };
        intro.Children.Add(UiTheme.Text("ВАШЕ КОЛЛЕКЦИОННОЕ ПРОСТРАНСТВО", 10, true, UiTheme.Cyan));
        intro.Children.Add(UiTheme.Text("Каждая находка\nна своём месте.", 29, true, Brushes.White));
        intro.Children.Add(UiTheme.Text("Управляйте предметами, следите за оценкой и сохраняйте историю коллекции в одном месте.", 13, false,
            UiTheme.Brush("#CBD9E6")));
        var openCollection = UiTheme.WorkspaceButton("Открыть коллекцию   →", (_, _) =>
            Open(new CollectionWindow(Database, User, this)), true);
        openCollection.HorizontalAlignment = HorizontalAlignment.Left;
        openCollection.Margin = new Thickness(0, 18, 0, 0);
        openCollection.Background = UiTheme.Brush("#1686D9");
        intro.Children.Add(openCollection);
        heroContent.Children.Add(intro);

        var illustration = UiTheme.CollectionWallpaper();
        illustration.Width = 300;
        illustration.Height = 220;
        illustration.Opacity = .85;
        illustration.HorizontalAlignment = HorizontalAlignment.Center;
        illustration.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(illustration, 1);
        heroContent.Children.Add(illustration);
        var hero = UiTheme.WorkspaceCard(heroContent, new Thickness(6, 10, 6, 8));
        hero.Padding = new Thickness(26, 22, 18, 22);
        hero.MinHeight = 250;
        hero.Background = new LinearGradientBrush(Color.FromRgb(15, 41, 66), Color.FromRgb(29, 82, 119), 0);
        hero.BorderBrush = UiTheme.Brush("#244D6C");
        Page.Children.Add(hero);

        var metrics = new UniformGrid { Columns = 3, Margin = new Thickness(0, 2, 0, 8) };
        metrics.Children.Add(Metric("ПРЕДМЕТОВ", items.Count.ToString("N0"), "Всего в коллекции", "#1686D9", out _itemCount, out _));
        metrics.Children.Add(Metric("ОЦЕНКА КОЛЛЕКЦИИ", $"{total:N0} ₽", "По последним оценкам", "#1E9B83", out _collectionValue, out _));
        metrics.Children.Add(Metric("ИЗМЕНЕНИЕ К ПОКУПКЕ", $"{total - spent:+#,##0;-#,##0;0} ₽", $"Вложено {spent:N0} ₽", "#D59B32", out _collectionChange, out _collectionChangeNote));
        Page.Children.Add(metrics);

        Page.Children.Add(SectionHeading("Недавно добавлено", "Последние предметы в вашей коллекции."));
        _recent = GridFor(items.Take(6));
        _recent.MaxHeight = 350;
        _recent.ContextMenu = new ContextMenu();
        var editMenuItem = new MenuItem { Header = "✎   Изменить предмет" };
        editMenuItem.Click += EditRecentItem;
        _recent.ContextMenu.Items.Add(editMenuItem);
        _recent.PreviewMouseRightButtonDown += SelectRecentItemOnRightClick;
        Page.Children.Add(UiTheme.WorkspaceCard(_recent, new Thickness(6, 2, 6, 8)));
    }

    private void SelectRecentItemOnRightClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
            return;

        var row = source as DataGridRow ?? FindVisualParent<DataGridRow>(source);
        if (row?.Item is CollectionItem item)
            _recent.SelectedItem = item;
    }

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        var parent = System.Windows.Media.VisualTreeHelper.GetParent(child);
        while (parent is not null)
        {
            if (parent is T typed)
                return typed;
            parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
        }
        return null;
    }

    private void EditRecentItem(object sender, RoutedEventArgs e)
    {
        if (_recent.SelectedItem is not CollectionItem selected)
        {
            MessageBox.Show("Выберите предмет правой кнопкой мыши.", "Редактирование",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new ItemEditorWindow(Database.GetCategories(), selected) { Owner = this };
        if (editor.ShowDialog() != true || editor.Result is null)
            return;

        try
        {
            Database.SaveItem(editor.Result, User.Id);
            Database.Log(User.Id, "Редактирование предмета", editor.Result.Name);
            RefreshOverview();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить предмет:\n{ex.Message}", "Ошибка данных",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshOverview()
    {
        var items = Database.GetItems(User.Role == "Администратор" ? null : User.Id);
        var total = items.Sum(x => x.EstimatedValue);
        var spent = items.Sum(x => x.PurchasePrice);
        _itemCount.Text = items.Count.ToString("N0");
        _collectionValue.Text = $"{total:N0} ₽";
        _collectionChange.Text = $"{total - spent:+#,##0;-#,##0;0} ₽";
        _collectionChangeNote.Text = $"Вложено {spent:N0} ₽";
        _recent.ItemsSource = items.Take(6).ToList();
    }

    private static Border Metric(string label, string value, string note, string accent, out TextBlock valueBlock, out TextBlock noteBlock)
    {
        var stack = new StackPanel();
        stack.Children.Add(UiTheme.Text(label, 10, true, UiTheme.Muted));
        valueBlock = UiTheme.Text(value, 27, true, UiTheme.Brush(accent));
        noteBlock = UiTheme.Text(note, 11, false, UiTheme.Muted);
        stack.Children.Add(valueBlock);
        stack.Children.Add(noteBlock);
        var content = new Grid();
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.Children.Add(new Border { Background = UiTheme.Brush(accent), CornerRadius = new CornerRadius(2) });
        var body = new Border { Child = stack, Padding = new Thickness(16, 8, 8, 8) };
        Grid.SetColumn(body, 1);
        content.Children.Add(body);
        var card = UiTheme.WorkspaceCard(content, new Thickness(5));
        card.Padding = new Thickness(14);
        return card;
    }
}
