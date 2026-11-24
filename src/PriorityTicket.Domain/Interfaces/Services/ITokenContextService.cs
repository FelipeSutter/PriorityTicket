using PriorityTicket.Domain.DTOs;
using System.Security.Claims;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface ITokenContextService
{
    Guid GetUserId();
    string GetUserEmail();
    string GetUserName();
    string GetUserRole();

    /// <summary>
    /// Id e role do usuário autenticado
    /// </summary>
    CurrentUser GetCurrentUser();

    /// <summary>
    /// Usuário autenticado ou null quando a requisição é anônima
    /// </summary>
    CurrentUser? TryGetCurrentUser();
    ClaimsPrincipal GetClaimsPrincipal();
}
