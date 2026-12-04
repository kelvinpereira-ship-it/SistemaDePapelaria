using MySqlConnector;
using PapelariaSistema.Data;
using PapelariaSistema.Models;

namespace PapelariaSistema.DAO;

internal sealed record AppUser(int Id, string Name, string Email, string Profile);

internal sealed class AuthRepository
{
    public async Task<int> CountUsersAsync()
    {
        await using var connection = Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT COUNT(*) FROM usuarios;", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task CreateFirstAdminAsync(string name, string email, string password)
    {
        await using var connection = Database.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var count = new MySqlCommand("SELECT COUNT(*) FROM usuarios FOR UPDATE;", connection, transaction);
        if (Convert.ToInt32(await count.ExecuteScalarAsync()) != 0)
            throw new InvalidOperationException("Já existe um usuário. Entre com uma conta existente.");

        const string sql = "INSERT INTO usuarios (nome, email, senha, perfil, ativo) VALUES (@nome, @email, @senha, 'ADMINISTRADOR', TRUE);";
        await using var insert = new MySqlCommand(sql, connection, transaction);
        insert.Parameters.AddWithValue("@nome", name.Trim());
        insert.Parameters.AddWithValue("@email", email.Trim());
        insert.Parameters.AddWithValue("@senha", PasswordHasher.Hash(password));
        await insert.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }

    public async Task<AppUser?> AuthenticateAsync(string email, string password)
    {
        const string sql = "SELECT id_usuario, nome, email, senha, perfil FROM usuarios WHERE email = @email AND ativo = TRUE LIMIT 1;";
        await using var connection = Database.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email.Trim());
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync() || !PasswordHasher.Verify(password, reader.GetString("senha")))
            return null;
        return new AppUser(reader.GetInt32("id_usuario"), reader.GetString("nome"),
            reader.GetString("email"), reader.GetString("perfil"));
    }
}
