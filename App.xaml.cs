using System.Windows;
using Kollekcioner.Services;
using Kollekcioner.Windows;

namespace Kollekcioner;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            var database = new DatabaseService();
            await database.InitializeAsync();
            var login = new LoginWindow(database);
            if (login.ShowDialog() == true && login.AuthenticatedUser is not null)
            {
                var main = new MainWindow(database, login.AuthenticatedUser);
                MainWindow = main;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
            }
            else
            {
                Shutdown();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось запустить приложение:\n{ex.Message}", "Ошибка запуска",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }
}
