using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Settings;
using PriorityTicket.Infra.Repositories;

namespace PriorityTicket.IoC.Configuration;
public static class PostgresConfiguration
{
    public static void ConfigurePostgres(this IServiceCollection services)
    {
        services.AddSingleton<IPostgresSettings, PostgresSettings>();
        services.AddSingleton<IPostgresRepository, PostgresRepository>();
    }
}
