using System.Data;

namespace PriorityTicket.Infra.Data.Settings;

public interface IPostgresSettings
{
    /// <summary>
    /// Connection string já normalizada para o Npgsql
    /// </summary>
    string ConnectionString { get; }

    IDbConnection CreateConnection();
}
