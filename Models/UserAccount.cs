namespace Kollekcioner.Models;

public sealed class UserAccount
{
    public long Id { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "Пользователь";
    public string DisplayName { get; set; } = "";
}
