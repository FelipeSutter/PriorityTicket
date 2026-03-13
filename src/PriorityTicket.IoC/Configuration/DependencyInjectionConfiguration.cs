using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Application.Services;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;
using PriorityTicket.Infra.Repositories;
using PriorityTicket.Infra.Security;

namespace PriorityTicket.IoC.Configuration;
public static class DependencyInjectionConfiguration
{

    public static void StartDependencyInjection(this IServiceCollection services)
    {
        // Application
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IVariableService, VariableService>();
        // Domain Services
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IVariableRepository, VariableRepository>();
    }

}
