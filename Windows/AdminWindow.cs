using System.Windows;
using System.Windows.Controls;
using Kollekcioner.Services;
using Microsoft.Data.Sqlite;

namespace Kollekcioner.Windows;

public sealed class AdminWindow : WorkspaceWindow
{
    private sealed class UserRow
    {
        public long Id { get; init; }
        public string Login { get; init; } = "";
        public string Role { get; init; } = "";
        public string Name { get; init; } = "";
        public string Status { get; init; } = "";
    }

    private readonly DataGrid _users;
    private readonly DataGrid _logs;
    private readonly TextBox _login = UiTheme.TextBox("Логин");
    private readonly TextBox _displayName = UiTheme.TextBox("Имя пользователя");
    private readonly System.Windows.Controls.PasswordBox _password = new() { Padding = new Thickness(8), Margin = new Thickness(4) };
    private readonly ComboBox _role = new() { Padding = new Thickness(8), Margin = new Thickness(4) };
    private readonly TextBox _categoryName = UiTheme.TextBox("Название справочной категории");

    public AdminWindow(DatabaseService database, Kollekcioner.Models.UserAccount user, MainWindow home)
        : base(database, user, home, "Управление", "Главная / Управление", "Управление")
    {
        Page.Children.Add(SectionHeading("Управление", "Пользователи, справочники и журнал действий."));

        var usersPanel = new StackPanel();
        usersPanel.Children.Add(UiTheme.Text("Пользователи", 18, true));
        usersPanel.Children.Add(UiTheme.Text("Создавайте учетные записи и назначайте им роль.", 12, false, UiTheme.Muted));
        var form = new WrapPanel { Margin = new Thickness(0, 4, 0, 8), VerticalAlignment = VerticalAlignment.Center };
        _login.Width = 150;
        _displayName.Width = 190;
        _password.Width = 150;
        _role.Width = 160;
        _role.Items.Add("Пользователь");
        _role.Items.Add("Администратор");
        _role.SelectedIndex = 0;
        form.Children.Add(_login);
        form.Children.Add(_displayName);
        form.Children.Add(_password);
        form.Children.Add(_role);
        form.Children.Add(UiTheme.WorkspaceButton("+   Создать пользователя", CreateUser, true));
        usersPanel.Children.Add(form);
        _users = GridFor(Array.Empty<object>());
        _users.MaxHeight = 190;
        usersPanel.Children.Add(_users);
        var deleteUserButton = UiTheme.WorkspaceButton("−   Удалить выбранного пользователя", DeleteUser, false);
        deleteUserButton.HorizontalAlignment = HorizontalAlignment.Left;
        usersPanel.Children.Add(deleteUserButton);
        Page.Children.Add(UiTheme.WorkspaceCard(usersPanel, new Thickness(6, 10, 6, 6)));

        var categoriesPanel = new StackPanel();
        categoriesPanel.Children.Add(UiTheme.Text("Справочник категорий", 18, true));
        categoriesPanel.Children.Add(UiTheme.Text("Добавьте категорию для классификации предметов.", 12, false, UiTheme.Muted));
        var categoryForm = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        _categoryName.Width = 260;
        categoryForm.Children.Add(_categoryName);
        categoryForm.Children.Add(UiTheme.WorkspaceButton("+   Добавить категорию", AddCategory, true));
        categoriesPanel.Children.Add(categoryForm);
        Page.Children.Add(UiTheme.WorkspaceCard(categoriesPanel, new Thickness(6)));

        var logsPanel = new StackPanel();
        logsPanel.Children.Add(UiTheme.Text("Журнал действий", 18, true));
        logsPanel.Children.Add(UiTheme.Text("Последние операции пользователей приложения.", 12, false, UiTheme.Muted));
        _logs = GridFor(Array.Empty<object>());
        _logs.MaxHeight = 260;
        logsPanel.Children.Add(_logs);
        Page.Children.Add(UiTheme.WorkspaceCard(logsPanel, new Thickness(6)));
        Loaded += (_, _) => RefreshData();
    }

    private void RefreshData()
    {
        _users.ItemsSource = Database.GetUsers()
            .Select(x => new UserRow { Id = x.Id, Login = x.Login, Role = x.Role, Name = x.Name, Status = x.Status })
            .ToList();
        _logs.ItemsSource = Database.GetLogs().Select(x => new { x.User, x.Action, x.Details, x.Date }).ToList();
    }

    private void DeleteUser(object sender, RoutedEventArgs e)
    {
        if (_users.SelectedItem is null)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Удаление пользователя",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_users.SelectedItem is not UserRow selected)
        {
            MessageBox.Show("Не удалось прочитать выбранного пользователя.", "Ошибка выбора",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        long userId = selected.Id;
        string login = selected.Login;
        if (userId == User.Id)
        {
            MessageBox.Show("Нельзя удалить собственную учетную запись.", "Удаление запрещено",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirmation = MessageBox.Show(
            $"Удалить пользователя «{login}»?\nБудут удалены его коллекция и связанные записи журнала.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes)
            return;

        try
        {
            Database.DeleteUser(userId, User.Id);
            Database.Log(User.Id, "Удаление пользователя", login);
            RefreshData();
            MessageBox.Show("Пользователь и его данные удалены.", "Готово",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Удаление запрещено",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show($"Не удалось удалить пользователя:\n{ex.Message}", "Ошибка данных",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CreateUser(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrWhiteSpace(_displayName.Text) ||
            _role.SelectedItem is not string role || _password.Password.Length < 8)
        {
            MessageBox.Show("Укажите логин и имя, выберите роль и задайте пароль не короче 8 символов.",
                "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            Database.CreateUser(_login.Text, _password.Password, _displayName.Text, role);
            Database.Log(User.Id, "Создание пользователя", _login.Text.Trim());
            _login.Clear();
            _displayName.Clear();
            _password.Clear();
            RefreshData();
        }
        catch (SqliteException ex)
        {
            MessageBox.Show($"Не удалось создать пользователя. Возможно, логин уже занят.\n{ex.Message}",
                "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddCategory(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_categoryName.Text))
        {
            MessageBox.Show("Введите название категории.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            Database.AddCategory(_categoryName.Text);
            Database.Log(User.Id, "Добавление категории", _categoryName.Text.Trim());
            _categoryName.Clear();
            MessageBox.Show("Категория добавлена. Она появится в списке при следующем открытии формы предмета.",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Категория уже существует", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (SqliteException ex)
        {
            MessageBox.Show($"Не удалось добавить категорию. Проверьте, не существует ли она уже.\n{ex.Message}",
                "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
