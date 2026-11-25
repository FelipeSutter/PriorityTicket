using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data;
using PriorityTicket.Infra.Data.Settings;
using PriorityTicket.Infra.Repositories;

namespace PriorityTicket.IoC.Configuration;

public static class PostgresConfiguration
{
    public static void ConfigurePostgres(this IServiceCollection services)
    {
        services.AddSingleton<IPostgresSettings, PostgresSettings>();
        services.AddSingleton<IPostgresRepository, PostgresRepository>();
        services.AddSingleton<DatabaseInitializer>();
    }

    /// <summary>
    /// Executa os scripts do banco na inicialização quando Database:InitializeOnStartup / SeedOnStartup = true
    /// </summary>
    public static Task InitializeDatabaseAsync(this WebApplication app)
        => app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
}
