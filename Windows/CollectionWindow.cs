using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Data.Sqlite;
using Kollekcioner.Models;
using Kollekcioner.Services;

namespace Kollekcioner.Windows;

public sealed class CollectionWindow : WorkspaceWindow
{
    private readonly DataGrid _grid;
    private readonly TextBox _search;
    private readonly ComboBox _category;
    private readonly UniformGrid _summary;

    public CollectionWindow(DatabaseService database, UserAccount user, MainWindow home, string? initialSearch = null)
        : base(database, user, home, "Коллекция", "Главная / Моя коллекция", "Моя коллекция")
    {
        Page.Children.Add(SectionHeading("Моя коллекция", "Поиск, фильтрация и сортировка предметов."));
        _summary = new UniformGrid { Columns = 3, Margin = new Thickness(0, 8, 0, 8) };
        Page.Children.Add(_summary);

        var filters = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        _search = UiTheme.TextBox("Название, страна или категория");
        _search.Width = 280;
        _search.Text = initialSearch ?? "";
        _category = new ComboBox { Width = 170, Margin = new Thickness(4), Padding = new Thickness(8) };
        _category.Items.Add("Все категории");
        foreach (var category in database.GetCategories()) _category.Items.Add(category);
        _category.SelectedIndex = 0;
        filters.Children.Add(_search);
        filters.Children.Add(_category);
        filters.Children.Add(UiTheme.WorkspaceButton("⌕   Найти", (_, _) => Refresh()));
        filters.Children.Add(UiTheme.WorkspaceButton("+   Тип коллекции", AddCategory));
        filters.Children.Add(UiTheme.WorkspaceButton("+   Добавить предмет", AddItem, true));
        Page.Children.Add(UiTheme.WorkspaceCard(filters, new Thickness(6, 4, 6, 8)));

        _grid = GridFor(Array.Empty<CollectionItem>());
        _grid.MaxHeight = 510;
        Page.Children.Add(UiTheme.WorkspaceCard(_grid));
        var actions = new WrapPanel();
        actions.Children.Add(UiTheme.WorkspaceButton("✎   Изменить предмет", EditItem));
        actions.Children.Add(UiTheme.WorkspaceButton("−   Удалить предмет", DeleteItem));
        Page.Children.Add(UiTheme.WorkspaceCard(actions, new Thickness(6, 2, 6, 8)));
        _search.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Refresh(); };
        Loaded += (_, _) => Refresh();
    }

    private void Refresh()
    {
        var items = Database.GetItems(User.Role == "Администратор" ? null : User.Id, _search.Text);
        if (_category.SelectedIndex > 0 && _category.SelectedItem is string category)
            items = items.Where(x => x.Category == category).ToList();
        _grid.ItemsSource = items;
        _summary.Children.Clear();
        _summary.Children.Add(SummaryCard("ПРЕДМЕТОВ", items.Count.ToString("N0"), "В текущем списке"));
        _summary.Children.Add(SummaryCard("ОЦЕНОЧНАЯ СТОИМОСТЬ", $"{items.Sum(x => x.EstimatedValue):N0} ₽", "По последним оценкам"));
        _summary.Children.Add(SummaryCard("КАТЕГОРИЙ", items.Select(x => x.Category).Distinct().Count().ToString(), "Представлено в списке"));
    }

    private void AddCategory(object sender, RoutedEventArgs e)
    {
        var categoryName = UiTheme.TextBox("Например, открытки или книги");
        var dialog = new Window
        {
            Title = "Новый тип коллекции",
            Owner = this,
            Width = 430,
            Height = 210,
            MinWidth = 390,
            MinHeight = 190,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = UiTheme.Paper,
            Icon = UiTheme.CoinIcon
        };
        var form = new StackPanel { Margin = new Thickness(20) };
        form.Children.Add(UiTheme.Text("Добавьте собственную категорию", 18, true));
        form.Children.Add(UiTheme.Text("Например: открытки, книги или значки.", 12, false, UiTheme.Muted));
        categoryName.Margin = new Thickness(4, 12, 4, 8);
        form.Children.Add(categoryName);
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(UiTheme.WorkspaceButton("Отмена", (_, _) => dialog.DialogResult = false));
        buttons.Children.Add(UiTheme.WorkspaceButton("✓   Добавить", (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(categoryName.Text))
            {
                MessageBox.Show(dialog, "Введите название категории.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            dialog.DialogResult = true;
        }, true));
        form.Children.Add(buttons);
        dialog.Content = form;

        if (dialog.ShowDialog() != true) return;
        try
        {
            Database.AddCategory(categoryName.Text);
            Database.Log(User.Id, "Добавление категории", categoryName.Text.Trim());
            _category.Items.Clear();
            _category.Items.Add("Все категории");
            foreach (var category in Database.GetCategories()) _category.Items.Add(category);
            _category.SelectedIndex = 0;
            Refresh();
            MessageBox.Show("Новый тип коллекции добавлен. Теперь его можно выбрать при добавлении предмета.",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Категория уже существует", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show($"Не удалось добавить категорию:\n{ex.Message}",
                "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static Border SummaryCard(string label, string value, string caption)
    {
        var content = new StackPanel();
        content.Children.Add(UiTheme.Text(label, 10, true, UiTheme.Muted));
        content.Children.Add(UiTheme.Text(value, 23, true, UiTheme.Accent));
        content.Children.Add(UiTheme.Text(caption, 11, false, UiTheme.Muted));
        var card = UiTheme.WorkspaceCard(content, new Thickness(5));
        card.BorderBrush = UiTheme.Brush("#E1EAF2");
        card.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
        return card;
    }

    private void AddItem(object sender, RoutedEventArgs e)
    {
        var editor = new ItemEditorWindow(Database.GetCategories()) { Owner = this };
        if (editor.ShowDialog() != true || editor.Result is null) return;
        try
        {
            Database.SaveItem(editor.Result, User.Id);
            Database.Log(User.Id, "Добавление предмета", editor.Result.Name);
            Refresh();
        }
        catch (Exception ex) { ShowDatabaseError(ex); }
    }

    private void EditItem(object sender, RoutedEventArgs e)
    {
        if (_grid.SelectedItem is not CollectionItem selected)
        {
            MessageBox.Show("Сначала выберите предмет в таблице.", "Редактирование", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var editor = new ItemEditorWindow(Database.GetCategories(), selected) { Owner = this };
        if (editor.ShowDialog() != true || editor.Result is null) return;
        try
        {
            Database.SaveItem(editor.Result, User.Id);
            Database.Log(User.Id, "Редактирование предмета", editor.Result.Name);
            Refresh();
        }
        catch (Exception ex) { ShowDatabaseError(ex); }
    }

    private void DeleteItem(object sender, RoutedEventArgs e)
    {
        if (_grid.SelectedItem is not CollectionItem selected)
        {
            MessageBox.Show("Сначала выберите предмет в таблице.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Удалить «{selected.Name}»? Это действие нельзя отменить.", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            Database.DeleteItem(selected.Id);
            Database.Log(User.Id, "Удаление предмета", selected.Name);
            Refresh();
        }
        catch (Exception ex) { ShowDatabaseError(ex); }
    }

    private static void ShowDatabaseError(Exception ex) =>
        MessageBox.Show($"Операция не выполнена:\n{ex.Message}", "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);
}
