using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Data;

namespace PriorityTicket.Infra.Data.Settings;

/// <summary>
/// Lê Postgres:ConnectionString (formato Npgsql ou URL postgresql://) e o fuso de Database:TimeZone
/// </summary>
public class PostgresSettings : IPostgresSettings
{
    public const string DefaultTimeZone = "America/Sao_Paulo";

    public string ConnectionString { get; }

    public PostgresSettings(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ConnectionString = PostgresConnectionString.Build(
            configuration["Postgres:ConnectionString"] ?? string.Empty,
            configuration["Database:TimeZone"] ?? DefaultTimeZone);
    }

    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }
}
