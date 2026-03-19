using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Interface para gerenciar a fila de priorização de tickets
/// </summary>
public interface ITicketPrioritizationQueue
{
    /// <summary>
    /// Enfileira um ticket para priorização assíncrona
    /// </summary>
    /// <param name="ticketId">ID do ticket a ser priorizado</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    ValueTask EnqueueAsync(TicketResponse ticketResponse, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove um ticket da fila de priorização
    /// </summary>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>ID do ticket ou null se nenhum disponível</returns>
    ValueTask<TicketResponse?> DequeueAsync(CancellationToken cancellationToken);
}
