using MySqlConnector;

namespace PapelariaSistema.Data;

internal static class Database
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("PAPELARIA_MYSQL") ??
        "Server=localhost;Port=3306;Database=papelaria_db;User ID=root;Password=;";

    public static MySqlConnection CreateConnection() => new(ConnectionString);
}
