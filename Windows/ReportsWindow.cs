using System.Text;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Kollekcioner.Models;
using Kollekcioner.Services;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace Kollekcioner.Windows;

public sealed class ReportsWindow : WorkspaceWindow
{
    public ReportsWindow(DatabaseService database, UserAccount user, MainWindow home)
        : base(database, user, home, "Отчёты", "Главная / Отчёты и резервная копия", "Отчёты и копия")
    {
        Page.Children.Add(SectionHeading("Отчёты и резервная копия", "Скачивайте данные в CSV и сохраняйте базу."));
        var cards = new System.Windows.Controls.Primitives.UniformGrid
        {
            Columns = 3,
            Margin = new Thickness(0, 10, 0, 0)
        };
        cards.Children.Add(ReportCard("01  /  CSV", "Состав коллекции",
            "Предметы, категории, страны, годы выпуска, состояние и стоимость.",
            "Экспортировать CSV", ExportCollection));
        cards.Children.Add(ReportCard("02  /  CSV", "История оценок",
            "История изменений стоимости предметов с датой и категорией.",
            "Скачать историю", ExportHistory));
        cards.Children.Add(ReportCard("03  /  SQLITE", "Резервная копия",
            "Сохраните согласованную копию локальной базы в выбранное место.",
            "Создать копию базы", Backup));
        Page.Children.Add(cards);
    }

    private static Border ReportCard(string label, string title, string description, string button, RoutedEventHandler action)
    {
        var stack = new System.Windows.Controls.StackPanel();
        stack.Children.Add(UiTheme.Text(label, 10, true, UiTheme.Accent));
        stack.Children.Add(UiTheme.Text(title, 19, true));
        stack.Children.Add(UiTheme.Text(description, 13, false, UiTheme.Muted));
        var actionButton = UiTheme.WorkspaceButton(button, action, true);
        actionButton.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
        actionButton.Margin = new Thickness(0, 18, 0, 0);
        stack.Children.Add(actionButton);
        var card = UiTheme.WorkspaceCard(stack, new Thickness(6));
        card.Padding = new Thickness(20);
        card.MinHeight = 230;
        card.BorderBrush = UiTheme.Brush("#E1EAF2");
        return card;
    }

    private void ExportCollection(object sender, RoutedEventArgs e)
    {
        var items = Database.GetItems(User.Role == "Администратор" ? null : User.Id);
        var csv = new StringBuilder("Название;Категория;Страна;Год;Состояние;Цена покупки;Оценочная стоимость;Заметки\r\n");
        foreach (var item in items)
            csv.AppendLine(string.Join(';', new[] { item.Name, item.Category, item.Country, item.Year.ToString(), item.Condition,
                item.PurchasePrice.ToString("0.00"), item.EstimatedValue.ToString("0.00"), item.Notes }.Select(Escape)));
        SaveCsv("collection.csv", csv.ToString(), "Отчёт коллекции");
    }

    private void ExportHistory(object sender, RoutedEventArgs e)
    {
        var history = Database.GetPriceHistory();
        var csv = new StringBuilder("Предмет;Категория;Дата;Оценочная стоимость\r\n");
        foreach (var row in history)
            csv.AppendLine(string.Join(';', new[] { row.Name, row.Category, row.Date, row.Value.ToString("0.00") }.Select(Escape)));
        SaveCsv("price-history.csv", csv.ToString(), "История оценок");
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private void SaveCsv(string fileName, string content, string label)
    {
        var dialog = new SaveFileDialog { FileName = fileName, Filter = "CSV-файл (*.csv)|*.csv", DefaultExt = ".csv" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, "\uFEFF" + content, new UTF8Encoding(true));
            Database.Log(User.Id, "Экспорт отчёта", label);
            MessageBox.Show($"Отчёт сохранён:\n{dialog.FileName}", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить отчёт:\n{ex.Message}", "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Backup(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = $"kollekcioner-backup-{DateTime.Now:yyyyMMdd-HHmm}.db", Filter = "База SQLite (*.db)|*.db", DefaultExt = ".db" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            Database.BackupTo(dialog.FileName);
            Database.Log(User.Id, "Резервное копирование", Path.GetFileName(dialog.FileName));
            MessageBox.Show($"Копия базы создана:\n{dialog.FileName}", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show($"SQLite не смогла создать копию:\n{ex.Message}", "Ошибка резервного копирования", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось создать копию:\n{ex.Message}", "Ошибка резервного копирования", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
