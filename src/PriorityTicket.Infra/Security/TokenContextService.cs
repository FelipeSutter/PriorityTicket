using Microsoft.AspNetCore.Http;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Services;
using System.Security.Claims;

namespace PriorityTicket.Infra.Security;

/// <summary>
/// Serviço para extrair informações do token JWT do contexto HTTP
/// </summary>
public class TokenContextService : ITokenContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TokenContextService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    public Guid GetUserId()
    {
        var userIdClaim = GetClaimsPrincipal().FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Não foi possível extrair o ID do usuário do token.");

        return userId;
    }

    public string GetUserEmail()
        => GetClaimsPrincipal().FindFirst(ClaimTypes.Email)?.Value
           ?? throw new UnauthorizedAccessException("Não foi possível extrair o email do usuário do token.");

    public string GetUserName()
        => GetClaimsPrincipal().FindFirst(ClaimTypes.Name)?.Value
           ?? throw new UnauthorizedAccessException("Não foi possível extrair o nome do usuário do token.");

    public string GetUserRole()
        => GetClaimsPrincipal().FindFirst(ClaimTypes.Role)?.Value
           ?? throw new UnauthorizedAccessException("Não foi possível extrair a role do usuário do token.");

    /// <summary>
    /// Id e role do usuário autenticado
    /// </summary>
    public CurrentUser GetCurrentUser()
        => TryGetCurrentUser() ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

    /// <summary>
    /// Usuário autenticado ou null quando a requisição é anônima/inválida
    /// </summary>
    public CurrentUser? TryGetCurrentUser()
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            return null;

        var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var roleClaim = principal.FindFirst(ClaimTypes.Role)?.Value;

        if (!Guid.TryParse(idClaim, out var id) || !Enum.TryParse<RoleEnum>(roleClaim, out var role))
            return null;

        return new CurrentUser(id, role);
    }

    public ClaimsPrincipal GetClaimsPrincipal()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User?.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Contexto HTTP não disponível ou usuário não autenticado.");

        return httpContext.User;
    }
}
