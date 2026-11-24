using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// Filtros opcionais da listagem de chamados (aplicados no banco, antes da paginação)
/// </summary>
public class TicketFilter
{
    public StatusEnum? Status { get; set; }
    public PriorityLevelEnum? PriorityLevel { get; set; }

    /// <summary>
    /// Busca por trecho do título ou da descrição (sem diferenciar maiúsculas/minúsculas)
    /// </summary>
    public string? Search { get; set; }
}
