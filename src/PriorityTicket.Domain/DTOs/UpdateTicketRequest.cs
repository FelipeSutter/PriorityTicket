using PriorityTicket.Domain.Bases;
using PriorityTicket.Domain.Enums;
using System.Text.Json.Serialization;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um ticket (usado por analistas/administradores para alterar o status e assumir o chamado)
/// </summary>
public class UpdateTicketRequest : TicketBase
{
    [JsonIgnore]
    public Guid Id { get; set; }

    /// <summary>
    /// Usuário que está atualizando (preenchido a partir do token). Passa a ser o analista responsável.
    /// </summary>
    [JsonIgnore]
    public Guid UserId { get; set; }

    public StatusEnum Status { get; set; }
}
