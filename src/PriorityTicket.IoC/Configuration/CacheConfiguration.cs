using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Infra.Cache;

namespace PriorityTicket.IoC.Configuration;

public static class CacheConfiguration
{
    /// <summary>
    /// Infraestrutura do cache distribuído: Redis quando Redis:ConnectionString estiver preenchida
    /// (variável Redis__ConnectionString); caso contrário, cache em memória da própria API.
    /// O serviço de cache dos chamados (ITicketCacheService) é registrado em DependencyInjectionConfiguration.
    /// </summary>
    public static void ConfigureCache(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CacheSettings>(configuration.GetSection(CacheSettings.SectionName));

        var redisConnectionString = configuration["Redis:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.ConfigurationOptions = RedisConnectionString.ToOptions(redisConnectionString);
                options.InstanceName = string.Empty;
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }
    }
}
