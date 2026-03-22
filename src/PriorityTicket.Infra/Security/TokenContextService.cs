using Microsoft.AspNetCore.Http;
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

    /// <summary>
    /// Obtém o ID do usuário a partir do token JWT
    /// </summary>
    public Guid GetUserId()
    {
        var principal = GetClaimsPrincipal();
        var userIdClaim = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new InvalidOperationException("Não foi possível extrair o ID do usuário do token.");

        return userId;
    }

    /// <summary>
    /// Obtém o email do usuário a partir do token JWT
    /// </summary>
    public string GetUserEmail()
    {
        var principal = GetClaimsPrincipal();
        var email = principal?.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("Não foi possível extrair o email do usuário do token.");

        return email;
    }

    /// <summary>
    /// Obtém o nome do usuário a partir do token JWT
    /// </summary>
    public string GetUserName()
    {
        var principal = GetClaimsPrincipal();
        var name = principal?.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Não foi possível extrair o nome do usuário do token.");

        return name;
    }

    /// <summary>
    /// Obtém a role do usuário a partir do token JWT
    /// </summary>
    public string GetUserRole()
    {
        var principal = GetClaimsPrincipal();
        var role = principal?.FindFirst(ClaimTypes.Role)?.Value;

        if (string.IsNullOrWhiteSpace(role))
            throw new InvalidOperationException("Não foi possível extrair a role do usuário do token.");

        return role;
    }

    /// <summary>
    /// Obtém o ClaimsPrincipal do contexto HTTP atual
    /// </summary>
    public ClaimsPrincipal GetClaimsPrincipal()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User == null)
            throw new InvalidOperationException("Contexto HTTP não disponível ou usuário não autenticado.");

        return httpContext.User;
    }
}
