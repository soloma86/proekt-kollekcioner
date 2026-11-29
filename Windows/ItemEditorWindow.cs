using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Kollekcioner.Models;

namespace Kollekcioner.Windows;

public sealed class ItemEditorWindow : Window
{
    private readonly TextBox _name = UiTheme.TextBox("Название предмета");
    private readonly ComboBox _category = new() { Padding = new Thickness(8), Margin = new Thickness(4) };
    private readonly TextBox _country = UiTheme.TextBox("Страна или регион");
    private readonly TextBox _year = UiTheme.TextBox("Например, 1980");
    private readonly ComboBox _condition = new() { Padding = new Thickness(8), Margin = new Thickness(4) };
    private readonly TextBox _purchase = UiTheme.TextBox("Сумма в рублях");
    private readonly TextBox _value = UiTheme.TextBox("Сумма в рублях");
    private readonly TextBox _notes = UiTheme.TextBox("Заметки");
    private readonly long _id;

    public CollectionItem? Result { get; private set; }

    public ItemEditorWindow(IReadOnlyCollection<string> categories, CollectionItem? item = null)
    {
        _id = item?.Id ?? 0;
        Title = item is null ? "Новый предмет" : "Редактирование предмета";
        Icon = UiTheme.CoinIcon;
        Width = 700;
        Height = 760;
        MinWidth = 620;
        MinHeight = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.Paper;
        var form = new StackPanel { Margin = new Thickness(24) };
        var heading = new StackPanel();
        heading.Children.Add(UiTheme.Text(item is null ? "НОВАЯ ЗАПИСЬ" : "РЕДАКТИРОВАНИЕ", 10, true, UiTheme.Cyan));
        heading.Children.Add(UiTheme.Text(item is null ? "Добавить предмет" : "Изменить предмет", 24, true, System.Windows.Media.Brushes.White));
        heading.Children.Add(UiTheme.Text("Основные сведения и актуальная оценка коллекционного предмета.", 13, false,
            UiTheme.Brush("#C4D4E1")));
        form.Children.Add(new Border
        {
            Background = UiTheme.Navy,
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20),
            Child = heading
        });

        foreach (var category in categories) _category.Items.Add(category);
        foreach (var state in new[] { "Отличное", "Очень хорошее", "Хорошее", "Среднее", "Плохое" }) _condition.Items.Add(state);
        var fields = new Grid { Margin = new Thickness(0, 14, 0, 4) };
        fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var i = 0; i < 4; i++)
            fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddField(fields, "Название", _name, 0, 0);
        AddField(fields, "Категория", _category, 0, 1);
        AddField(fields, "Страна / регион", _country, 1, 0);
        AddField(fields, "Год выпуска", _year, 1, 1);
        AddField(fields, "Состояние", _condition, 2, 0);
        AddField(fields, "Цена покупки, ₽", _purchase, 2, 1);
        AddField(fields, "Текущая оценка, ₽", _value, 3, 0);
        _notes.AcceptsReturn = true;
        _notes.TextWrapping = TextWrapping.Wrap;
        _notes.MinHeight = 74;
        AddField(fields, "Заметки", _notes, 3, 1);
        form.Children.Add(UiTheme.WorkspaceCard(fields, new Thickness(0)));

        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(UiTheme.WorkspaceButton("Отмена", (_, _) => DialogResult = false));
        buttons.Children.Add(UiTheme.WorkspaceButton("✓   Сохранить", Save, true));
        form.Children.Add(buttons);
        Content = new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        if (item is not null)
        {
            _name.Text = item.Name;
            _category.SelectedItem = item.Category;
            _country.Text = item.Country;
            _year.Text = item.Year.ToString(CultureInfo.CurrentCulture);
            _condition.SelectedItem = item.Condition;
            _purchase.Text = item.PurchasePrice.ToString(CultureInfo.CurrentCulture);
            _value.Text = item.EstimatedValue.ToString(CultureInfo.CurrentCulture);
            _notes.Text = item.Notes;
        }
        else
        {
            _category.SelectedIndex = 0;
            _condition.SelectedIndex = 0;
            _year.Text = DateTime.Now.Year.ToString(CultureInfo.CurrentCulture);
            _purchase.Text = "0";
            _value.Text = "0";
        }
    }

    private static void AddField(Grid grid, string label, Control control, int row, int column)
    {
        var field = new StackPanel { Margin = new Thickness(column == 0 ? 0 : 10, 4, column == 0 ? 10 : 0, 8) };
        field.Children.Add(UiTheme.Text(label, 12, true));
        control.Margin = new Thickness(0, 5, 0, 0);
        field.Children.Add(control);
        Grid.SetRow(field, row);
        Grid.SetColumn(field, column);
        grid.Children.Add(field);
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_country.Text) ||
            _category.SelectedItem is not string category || _condition.SelectedItem is not string condition)
        {
            MessageBox.Show("Заполните название, страну, категорию и состояние.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!int.TryParse(_year.Text, out var year) || year < 0 || year > DateTime.Now.Year + 1)
        {
            MessageBox.Show("Укажите корректный год выпуска.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!TryMoney(_purchase.Text, out var purchase) || !TryMoney(_value.Text, out var value) || purchase < 0 || value < 0)
        {
            MessageBox.Show("Стоимость должна быть числом не меньше нуля.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Result = new CollectionItem
        {
            Id = _id, Name = _name.Text.Trim(), Category = category, Country = _country.Text.Trim(),
            Year = year, Condition = condition, PurchasePrice = purchase, EstimatedValue = value, Notes = _notes.Text.Trim()
        };
        DialogResult = true;
    }

    private static bool TryMoney(string text, out decimal amount) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out amount) ||
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
}
