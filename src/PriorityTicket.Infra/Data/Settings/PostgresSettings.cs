using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Data;

namespace PriorityTicket.Infra.Data.Settings;
public class PostgresSettings : IPostgresSettings
{

    private readonly IConfiguration _configuration;
    private readonly string _connectionString;

    public PostgresSettings(IConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _connectionString = _configuration["Postgres:ConnectionString"] ?? throw new InvalidOperationException("Connection string para PostgreSQL não encontrada.");
    }

    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
