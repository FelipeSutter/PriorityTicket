using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Infra.Data.Settings;

namespace PriorityTicket.IoC.Configuration;
public static class PostgresConfiguration
{
    public static void ConfigurePostgres(this IServiceCollection services)
    {
        services.AddSingleton<IPostgresSettings, PostgresSettings>();
    }
}
