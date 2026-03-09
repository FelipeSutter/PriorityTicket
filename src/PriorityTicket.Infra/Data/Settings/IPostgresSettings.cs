using System.Data;

namespace PriorityTicket.Infra.Data.Settings;
public interface IPostgresSettings
{
    public IDbConnection CreateConnection();
}
