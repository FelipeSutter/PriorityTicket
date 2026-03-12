using Microsoft.Extensions.DependencyInjection;

namespace PriorityTicket.IoC.Configuration;
public static class DapperConfiguration
{
    public static void ConfigureDapperSnakeCase(this IServiceCollection services)
    {
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
}
