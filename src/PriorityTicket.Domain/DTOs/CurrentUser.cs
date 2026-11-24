using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// Usuário autenticado que está executando a requisição (extraído do token JWT)
/// </summary>
public sealed record CurrentUser(Guid Id, RoleEnum Role)
{
    /// <summary>
    /// Analistas e administradores atendem chamados
    /// </summary>
    public bool IsStaff => Role is RoleEnum.Analyst or RoleEnum.Admin;

    public bool IsAdmin => Role == RoleEnum.Admin;
}
