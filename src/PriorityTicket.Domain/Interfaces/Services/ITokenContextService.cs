using System.Security.Claims;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Interface para extrair informações do token JWT do contexto HTTP
/// </summary>
public interface ITokenContextService
{
    /// <summary>
    /// Obtém o ID do usuário a partir do token JWT
    /// </summary>
    Guid GetUserId();

    /// <summary>
    /// Obtém o email do usuário a partir do token JWT
    /// </summary>
    string GetUserEmail();

    /// <summary>
    /// Obtém o nome do usuário a partir do token JWT
    /// </summary>
    string GetUserName();

    /// <summary>
    /// Obtém a role do usuário a partir do token JWT
    /// </summary>
    string GetUserRole();

    /// <summary>
    /// Obtém o ClaimsPrincipal do contexto HTTP atual
    /// </summary>
    ClaimsPrincipal GetClaimsPrincipal();
}
