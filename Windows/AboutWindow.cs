using System.Text.Json;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Kollekcioner.Models;
using Kollekcioner.Services;

namespace Kollekcioner.Windows;

public sealed class AboutWindow : WorkspaceWindow
{
    private sealed class StudentProfile
    {
        public string FullName { get; set; } = "";
        public string Group { get; set; } = "";
    }

    private readonly string _profilePath;
    private readonly TextBox _fullName = UiTheme.TextBox("Фамилия, имя и отчество");
    private readonly TextBox _group = UiTheme.TextBox("Например, ИС-21");

    public AboutWindow(DatabaseService database, UserAccount user, MainWindow home)
        : base(database, user, home, "О программе", "Главная / О программе", "О программе")
    {
        var directory = Path.GetDirectoryName(database.DatabasePath)!;
        _profilePath = Path.Combine(directory, "student-profile.json");
        Page.Children.Add(SectionHeading("О программе и контакты", "Учебный проект: органайзер коллекции с оценкой стоимости."));
        var profileForm = new StackPanel();
        profileForm.Children.Add(UiTheme.Text("Данные студента", 18, true));
        profileForm.Children.Add(UiTheme.Text("Сведения хранятся локально на этом компьютере.", 13, false, UiTheme.Muted));
        AddField(profileForm, "ФИО", _fullName);
        AddField(profileForm, "Учебная группа", _group);
        var saveButton = UiTheme.WorkspaceButton("✓   Сохранить данные", SaveProfile, true);
        saveButton.HorizontalAlignment = HorizontalAlignment.Left;
        saveButton.Margin = new Thickness(0, 4, 0, 0);
        profileForm.Children.Add(saveButton);
        Page.Children.Add(UiTheme.WorkspaceCard(profileForm, new Thickness(6, 10, 6, 6)));
        Loaded += (_, _) => LoadProfile();
    }

    private static void AddField(Panel panel, string label, TextBox input)
    {
        panel.Children.Add(UiTheme.Text(label, 12, true));
        input.Margin = new Thickness(0, 4, 0, 12);
        panel.Children.Add(input);
    }

    private void LoadProfile()
    {
        if (!File.Exists(_profilePath)) return;
        try
        {
            var profile = JsonSerializer.Deserialize<StudentProfile>(File.ReadAllText(_profilePath));
            if (profile is null) throw new InvalidDataException("Файл профиля пуст или имеет неверный формат.");
            _fullName.Text = profile.FullName;
            _group.Text = profile.Group;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось прочитать профиль:\n{ex.Message}", "Ошибка профиля", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveProfile(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_fullName.Text) || string.IsNullOrWhiteSpace(_group.Text))
        {
            MessageBox.Show("Заполните ФИО и учебную группу.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            File.WriteAllText(_profilePath, JsonSerializer.Serialize(new StudentProfile
            {
                FullName = _fullName.Text.Trim(),
                Group = _group.Text.Trim()
            }, new JsonSerializerOptions { WriteIndented = true }));
            Database.Log(User.Id, "Обновление профиля студента", _group.Text.Trim());
            MessageBox.Show("Контактные данные сохранены.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить профиль:\n{ex.Message}", "Ошибка профиля", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
