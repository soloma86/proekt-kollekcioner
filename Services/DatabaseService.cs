using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Kollekcioner.Models;

namespace Kollekcioner.Services;

public sealed class DatabaseService
{
    private readonly string _connectionString;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public string DatabasePath { get; }

    public DatabaseService()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kollekcioner");
        Directory.CreateDirectory(folder);
        DatabasePath = Path.Combine(folder, "collection.db");
        _connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, ForeignKeys = true }.ToString();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
        return connection;
    }

    public async Task InitializeAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Login TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Salt TEXT NOT NULL,
                Role TEXT NOT NULL CHECK(Role IN ('Администратор','Пользователь')),
                DisplayName TEXT NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE IF NOT EXISTS Categories (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE
            );
            CREATE TABLE IF NOT EXISTS CollectionItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL REFERENCES Users(Id),
                CategoryId INTEGER NOT NULL REFERENCES Categories(Id),
                Name TEXT NOT NULL,
                Country TEXT NOT NULL,
                Year INTEGER NOT NULL,
                Condition TEXT NOT NULL,
                PurchasePrice REAL NOT NULL,
                EstimatedValue REAL NOT NULL,
                Notes TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE TABLE IF NOT EXISTS PriceHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ItemId INTEGER NOT NULL REFERENCES CollectionItems(Id) ON DELETE CASCADE,
                RecordedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                Value REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS ActionLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER REFERENCES Users(Id),
                Action TEXT NOT NULL,
                Details TEXT NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            """;
        await command.ExecuteNonQueryAsync();

        var historyBackfill = connection.CreateCommand();
        historyBackfill.CommandText = """
            INSERT INTO PriceHistory(ItemId,Value)
            SELECT i.Id,i.EstimatedValue FROM CollectionItems i
            WHERE NOT EXISTS (SELECT 1 FROM PriceHistory p WHERE p.ItemId=i.Id);
            """;
        await historyBackfill.ExecuteNonQueryAsync();

        var countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Users;";
        if (Convert.ToInt32(await countCommand.ExecuteScalarAsync(), Invariant) == 0)
            await SeedAsync(connection);
    }

    private static async Task SeedAsync(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        foreach (var category in new[] { "Монеты", "Марки", "Винил" })
        {
            var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "INSERT INTO Categories(Name) VALUES($name);";
            cmd.Parameters.AddWithValue("$name", category);
            await cmd.ExecuteNonQueryAsync();
        }

        await AddUserSeed(connection, transaction, "admin", "Admin123!", "Администратор", "Администратор");
        await AddUserSeed(connection, transaction, "collector", "User123!", "Пользователь", "Демо-коллекционер");

        var seeds = new (string Name, string Category, string Country, int Year, string Condition, double Cost, double Value)[]
        {
            ("Пётр I, медный грош","Монеты","Российская империя",1718,"Хорошее",4500,6200),
            ("Екатерина II, 5 копеек","Монеты","Российская империя",1788,"Хорошее",1800,2300),
            ("Николай II, 1 рубль","Монеты","Российская империя",1898,"Очень хорошее",3200,4100),
            ("2 копейки СССР","Монеты","СССР",1924,"Хорошее",800,1200),
            ("1 рубль «Гагарин»","Монеты","СССР",1981,"Отличное",250,450),
            ("10 рублей, биметалл","Монеты","Россия",2005,"Отличное",120,180),
            ("Полтинник 1924 года","Монеты","СССР",1924,"Среднее",950,1450),
            ("Монета «Сочи»","Монеты","Россия",2014,"Отличное",700,950),
            ("Марка «Цеппелин»","Марки","Германия",1931,"Хорошее",5600,7200),
            ("Первые марки России","Марки","Российская империя",1858,"Среднее",9000,12500),
            ("Олимпиада-80, серия","Марки","СССР",1979,"Отличное",650,900),
            ("Фауна: зубр","Марки","Беларусь",1996,"Отличное",180,260),
            ("Космос, памятная серия","Марки","СССР",1964,"Хорошее",450,720),
            ("Почтовый блок «Эрмитаж»","Марки","Россия",2004,"Отличное",320,500),
            ("Птицы России, серия","Марки","Россия",2001,"Отличное",400,590),
            ("Марка «Аврора»","Марки","СССР",1977,"Хорошее",150,240),
            ("The Dark Side of the Moon","Винил","Великобритания",1973,"Хорошее",4200,5800),
            ("Kind of Blue","Винил","США",1959,"Хорошее",5100,6700),
            ("Abbey Road","Винил","Великобритания",1969,"Очень хорошее",3500,4600),
            ("Группа крови","Винил","СССР",1988,"Хорошее",2800,3900),
            ("Мелодия: Чайковский","Винил","СССР",1975,"Отличное",650,980),
            ("Thriller","Винил","США",1982,"Хорошее",1900,2600),
            ("Земляне — Красные кони","Винил","СССР",1982,"Среднее",800,1150),
            ("Nevermind","Винил","США",1991,"Очень хорошее",3300,4450)
        };
        foreach (var item in seeds)
        {
            var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = """
                INSERT INTO CollectionItems(UserId,CategoryId,Name,Country,Year,Condition,PurchasePrice,EstimatedValue,Notes)
                VALUES(2,(SELECT Id FROM Categories WHERE Name=$category),$name,$country,$year,$condition,$cost,$value,'Демонстрационная запись');
                """;
            cmd.Parameters.AddWithValue("$category", item.Category);
            cmd.Parameters.AddWithValue("$name", item.Name);
            cmd.Parameters.AddWithValue("$country", item.Country);
            cmd.Parameters.AddWithValue("$year", item.Year);
            cmd.Parameters.AddWithValue("$condition", item.Condition);
            cmd.Parameters.AddWithValue("$cost", item.Cost);
            cmd.Parameters.AddWithValue("$value", item.Value);
            await cmd.ExecuteNonQueryAsync();
            var history = connection.CreateCommand();
            history.Transaction = transaction;
            history.CommandText = "INSERT INTO PriceHistory(ItemId,Value) VALUES(last_insert_rowid(),$value);";
            history.Parameters.AddWithValue("$value", item.Value);
            await history.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
    }

    private static async Task AddUserSeed(SqliteConnection connection, SqliteTransaction transaction, string login, string password, string role, string name)
    {
        CreatePasswordHash(password, out var hash, out var salt);
        var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "INSERT INTO Users(Login,PasswordHash,Salt,Role,DisplayName) VALUES($login,$hash,$salt,$role,$name);";
        cmd.Parameters.AddWithValue("$login", login);
        cmd.Parameters.AddWithValue("$hash", hash);
        cmd.Parameters.AddWithValue("$salt", salt);
        cmd.Parameters.AddWithValue("$role", role);
        cmd.Parameters.AddWithValue("$name", name);
        await cmd.ExecuteNonQueryAsync();
    }

    public UserAccount? Authenticate(string login, string password)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id,Login,PasswordHash,Salt,Role,DisplayName FROM Users WHERE Login=$login AND IsActive=1;";
        cmd.Parameters.AddWithValue("$login", login.Trim());
        using var reader = cmd.ExecuteReader();
        if (!reader.Read() || !VerifyPassword(password, reader.GetString(2), reader.GetString(3))) return null;
        return new UserAccount { Id = reader.GetInt64(0), Login = reader.GetString(1), Role = reader.GetString(4), DisplayName = reader.GetString(5) };
    }

    public List<CollectionItem> GetItems(long? userId = null, string? search = null)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT i.Id,i.Name,c.Name,i.Country,i.Year,i.Condition,i.PurchasePrice,i.EstimatedValue,i.Notes
            FROM CollectionItems i JOIN Categories c ON c.Id=i.CategoryId
            WHERE ($userId IS NULL OR i.UserId=$userId)
            ORDER BY i.Name COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$userId", userId is null ? DBNull.Value : userId.Value);
        using var reader = cmd.ExecuteReader();
        var result = new List<CollectionItem>();
        while (reader.Read())
        {
            result.Add(new CollectionItem
            {
                Id = reader.GetInt64(0), Name = reader.GetString(1), Category = reader.GetString(2),
                Country = reader.GetString(3), Year = reader.GetInt32(4), Condition = reader.GetString(5),
                PurchasePrice = Convert.ToDecimal(reader.GetDouble(6), Invariant),
                EstimatedValue = Convert.ToDecimal(reader.GetDouble(7), Invariant), Notes = reader.GetString(8)
            });
        }
        var query = search?.Trim();
        return string.IsNullOrEmpty(query)
            ? result
            : result.Where(item =>
                item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Country.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Category.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public List<string> GetCategories()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Name FROM Categories ORDER BY Name;";
        using var reader = cmd.ExecuteReader();
        var result = new List<string>();
        while (reader.Read()) result.Add(reader.GetString(0));
        return result;
    }

    public void SaveItem(CollectionItem item, long userId)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = item.Id == 0
            ? """
              INSERT INTO CollectionItems(UserId,CategoryId,Name,Country,Year,Condition,PurchasePrice,EstimatedValue,Notes)
              VALUES($user,(SELECT Id FROM Categories WHERE Name=$category),$name,$country,$year,$condition,$cost,$value,$notes);
              """
            : """
              UPDATE CollectionItems SET CategoryId=(SELECT Id FROM Categories WHERE Name=$category),Name=$name,Country=$country,
                  Year=$year,Condition=$condition,PurchasePrice=$cost,EstimatedValue=$value,Notes=$notes WHERE Id=$id;
              """;
        AddItemParameters(cmd, item);
        if (item.Id == 0) cmd.Parameters.AddWithValue("$user", userId);
        else cmd.Parameters.AddWithValue("$id", item.Id);
        cmd.ExecuteNonQuery();
        long itemId;
        if (item.Id == 0)
        {
            using var idQuery = connection.CreateCommand();
            idQuery.Transaction = transaction;
            idQuery.CommandText = "SELECT last_insert_rowid();";
            itemId = (long)(idQuery.ExecuteScalar() ?? 0L);
        }
        else itemId = item.Id;
        using var history = connection.CreateCommand();
        history.Transaction = transaction;
        history.CommandText = "INSERT INTO PriceHistory(ItemId,Value) VALUES($id,$value);";
        history.Parameters.AddWithValue("$id", itemId);
        history.Parameters.AddWithValue("$value", item.EstimatedValue);
        history.ExecuteNonQuery();
        transaction.Commit();
    }

    private static void AddItemParameters(SqliteCommand cmd, CollectionItem item)
    {
        cmd.Parameters.AddWithValue("$category", item.Category);
        cmd.Parameters.AddWithValue("$name", item.Name);
        cmd.Parameters.AddWithValue("$country", item.Country);
        cmd.Parameters.AddWithValue("$year", item.Year);
        cmd.Parameters.AddWithValue("$condition", item.Condition);
        cmd.Parameters.AddWithValue("$cost", item.PurchasePrice);
        cmd.Parameters.AddWithValue("$value", item.EstimatedValue);
        cmd.Parameters.AddWithValue("$notes", item.Notes);
    }

    public void DeleteItem(long itemId)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM CollectionItems WHERE Id=$id;";
        cmd.Parameters.AddWithValue("$id", itemId);
        cmd.ExecuteNonQuery();
    }

    public void Log(long? userId, string action, string details)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO ActionLogs(UserId,Action,Details) VALUES($user,$action,$details);";
        cmd.Parameters.AddWithValue("$user", userId is null ? DBNull.Value : userId.Value);
        cmd.Parameters.AddWithValue("$action", action);
        cmd.Parameters.AddWithValue("$details", details);
        cmd.ExecuteNonQuery();
    }

    public List<(long Id, string Login, string Role, string Name, string Status)> GetUsers()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id,Login,Role,DisplayName,CASE IsActive WHEN 1 THEN 'Активен' ELSE 'Отключён' END FROM Users ORDER BY Login;";
        using var reader = cmd.ExecuteReader();
        var users = new List<(long, string, string, string, string)>();
        while (reader.Read()) users.Add((reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4)));
        return users;
    }

    public void DeleteUser(long userId, long requestingUserId)
    {
        if (userId == requestingUserId)
            throw new InvalidOperationException("Нельзя удалить собственную учетную запись.");

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        using var roleCommand = connection.CreateCommand();
        roleCommand.Transaction = transaction;
        roleCommand.CommandText = "SELECT Role FROM Users WHERE Id=$id;";
        roleCommand.Parameters.AddWithValue("$id", userId);
        var role = roleCommand.ExecuteScalar() as string;
        if (role is null)
            throw new InvalidOperationException("Пользователь уже удален.");

        if (role == "Администратор")
        {
            using var adminCommand = connection.CreateCommand();
            adminCommand.Transaction = transaction;
            adminCommand.CommandText = "SELECT COUNT(*) FROM Users WHERE Role='Администратор' AND IsActive=1;";
            if (Convert.ToInt32(adminCommand.ExecuteScalar(), Invariant) <= 1)
                throw new InvalidOperationException("Нельзя удалить единственного активного администратора.");
        }

        using var deleteItems = connection.CreateCommand();
        deleteItems.Transaction = transaction;
        deleteItems.CommandText = "DELETE FROM CollectionItems WHERE UserId=$id;";
        deleteItems.Parameters.AddWithValue("$id", userId);
        deleteItems.ExecuteNonQuery();

        using var deleteLogs = connection.CreateCommand();
        deleteLogs.Transaction = transaction;
        deleteLogs.CommandText = "DELETE FROM ActionLogs WHERE UserId=$id;";
        deleteLogs.Parameters.AddWithValue("$id", userId);
        deleteLogs.ExecuteNonQuery();

        using var deleteUser = connection.CreateCommand();
        deleteUser.Transaction = transaction;
        deleteUser.CommandText = "DELETE FROM Users WHERE Id=$id;";
        deleteUser.Parameters.AddWithValue("$id", userId);
        deleteUser.ExecuteNonQuery();

        transaction.Commit();
    }

    public void CreateUser(string login, string password, string displayName, string role)
    {
        CreatePasswordHash(password, out var hash, out var salt);
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Users(Login,PasswordHash,Salt,Role,DisplayName) VALUES($login,$hash,$salt,$role,$name);";
        cmd.Parameters.AddWithValue("$login", login.Trim());
        cmd.Parameters.AddWithValue("$hash", hash);
        cmd.Parameters.AddWithValue("$salt", salt);
        cmd.Parameters.AddWithValue("$role", role);
        cmd.Parameters.AddWithValue("$name", displayName.Trim());
        cmd.ExecuteNonQuery();
    }

    public void AddCategory(string name)
    {
        var normalizedName = name.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
            throw new ArgumentException("Название категории не может быть пустым.", nameof(name));
        if (GetCategories().Any(category => string.Equals(category, normalizedName, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Категория «{normalizedName}» уже существует.");

        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Categories(Name) VALUES($name);";
        cmd.Parameters.AddWithValue("$name", normalizedName);
        cmd.ExecuteNonQuery();
    }

    public List<(string User, string Action, string Details, string Date)> GetLogs()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT COALESCE(u.Login,'Система'),l.Action,l.Details,l.CreatedAt
            FROM ActionLogs l LEFT JOIN Users u ON u.Id=l.UserId ORDER BY l.Id DESC LIMIT 200;
            """;
        using var reader = cmd.ExecuteReader();
        var logs = new List<(string, string, string, string)>();
        while (reader.Read()) logs.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        return logs;
    }

    public List<(string Name, string Category, string Date, decimal Value)> GetPriceHistory()
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT i.Name,c.Name,p.RecordedAt,p.Value FROM PriceHistory p
            JOIN CollectionItems i ON i.Id=p.ItemId JOIN Categories c ON c.Id=i.CategoryId
            ORDER BY p.Id DESC;
            """;
        using var reader = cmd.ExecuteReader();
        var rows = new List<(string, string, string, decimal)>();
        while (reader.Read()) rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), Convert.ToDecimal(reader.GetDouble(3), Invariant)));
        return rows;
    }

    public void BackupTo(string destination)
    {
        using var source = new SqliteConnection(_connectionString);
        using var target = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = destination }.ToString());
        source.Open();
        target.Open();
        source.BackupDatabase(target);
    }

    private static void CreatePasswordHash(string password, out string hash, out string salt)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, 210_000, HashAlgorithmName.SHA256, 32);
        salt = Convert.ToBase64String(saltBytes);
        hash = Convert.ToBase64String(hashBytes);
    }

    private static bool VerifyPassword(string password, string hash, string salt)
    {
        var expected = Convert.FromBase64String(hash);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), 210_000, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
