namespace PriorityTicket.Infra.Repositories;

using Dapper;
using PriorityTicket.Domain.Entities;
using PriorityTicket.Infra.Data;
using System.Data;

/// <summary>
/// Repositório de usuários usando Dapper
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly DatabaseConnection _dbConnection;
    private const string TableName = "\"user\"";

    public UserRepository(DatabaseConnection dbConnection)
    {
        _dbConnection = dbConnection ?? throw new ArgumentNullException(nameof(dbConnection));
    }

    /// <summary>
    /// Cria um novo usuário
    /// </summary>
    public async Task<User> CreateAsync(User user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        const string query = $@"
            INSERT INTO {TableName} (id, name, email, password_hash, role, created_at, updated_at)
            VALUES (@Id, @Name, @Email, @PasswordHash, @Role, @CreatedAt, @UpdatedAt)
            RETURNING *;";

        using var connection = _dbConnection.CreateConnection();
        var result = await connection.QueryFirstOrDefaultAsync<User>(query, user);
        
        return result ?? throw new InvalidOperationException("Falha ao criar usuário.");
    }

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    public async Task<User?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        const string query = $@"
            SELECT 
                id, name, email, password_hash, role, created_at, updated_at
            FROM {TableName}
            WHERE id = @Id;";

        using var connection = _dbConnection.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<User>(query, new { Id = id });
    }

    /// <summary>
    /// Obtém um usuário por email
    /// </summary>
    public async Task<User?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.", nameof(email));

        const string query = $@"
            SELECT 
                id, name, email, password_hash, role, created_at, updated_at
            FROM {TableName}
            WHERE email = @Email;";

        using var connection = _dbConnection.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<User>(query, new { Email = email });
    }

    /// <summary>
    /// Obtém todos os usuários
    /// </summary>
    public async Task<IEnumerable<User>> GetAllAsync()
    {
        const string query = $@"
            SELECT 
                id, name, email, password_hash, role, created_at, updated_at
            FROM {TableName}
            ORDER BY created_at DESC;";

        using var connection = _dbConnection.CreateConnection();
        return await connection.QueryAsync<User>(query);
    }

    /// <summary>
    /// Atualiza um usuário
    /// </summary>
    public async Task<User> UpdateAsync(User user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        const string query = $@"
            UPDATE {TableName}
            SET name = @Name, email = @Email, password_hash = @PasswordHash, role = @Role, updated_at = @UpdatedAt
            WHERE id = @Id
            RETURNING *;";

        using var connection = _dbConnection.CreateConnection();
        var result = await connection.QueryFirstOrDefaultAsync<User>(query, user);
        
        return result ?? throw new InvalidOperationException("Falha ao atualizar usuário.");
    }

    /// <summary>
    /// Deleta um usuário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        const string query = $@"
            DELETE FROM {TableName}
            WHERE id = @Id;";

        using var connection = _dbConnection.CreateConnection();
        var affectedRows = await connection.ExecuteAsync(query, new { Id = id });
        
        return affectedRows > 0;
    }

    /// <summary>
    /// Verifica se um email já existe
    /// </summary>
    public async Task<bool> EmailExistsAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.", nameof(email));

        const string query = $@"
            SELECT COUNT(1) FROM {TableName}
            WHERE email = @Email;";

        using var connection = _dbConnection.CreateConnection();
        var count = await connection.QueryFirstOrDefaultAsync<int>(query, new { Email = email });
        
        return count > 0;
    }
}
