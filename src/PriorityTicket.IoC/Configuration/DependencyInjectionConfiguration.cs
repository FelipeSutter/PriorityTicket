using Microsoft.Extensions.DependencyInjection;
using PriorityTicket.Application.HostedServices;
using PriorityTicket.Application.Queues;
using PriorityTicket.Application.Services;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;
using PriorityTicket.Infra.Cache;
using PriorityTicket.Infra.Repositories;
using PriorityTicket.Infra.Security;

namespace PriorityTicket.IoC.Configuration;

public static class DependencyInjectionConfiguration
{
    public static void StartDependencyInjection(this IServiceCollection services)
    {
        // Application Services
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IVariableService, VariableService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IDashboardService, DashboardService>();

        // Domain Services
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPrioritizationService, PrioritizationService>();
        services.AddScoped<ITokenContextService, TokenContextService>();

        // Infrastructure Services
        services.AddHttpContextAccessor();

        // Cache Services (Redis ou memória: configurado em CacheConfiguration)
        services.AddSingleton<ITicketCacheService, DistributedTicketCacheService>();

        // Queue Services
        services.AddSingleton<ITicketPrioritizationQueue>(_ => new DefaultTicketPrioritizationQueue(capacity: 1000));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IVariableRepository, VariableRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketVariableRepository, TicketVariableRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ITicketStatusLogRepository, TicketStatusLogRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();

        // Hosted Services
        services.AddHostedService<TicketPrioritizationHostedService>();
    }
}
