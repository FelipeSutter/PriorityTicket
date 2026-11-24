namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Fila (em memória) de chamados aguardando priorização
/// </summary>
public interface ITicketPrioritizationQueue
{
    ValueTask EnqueueAsync(Guid ticketId, CancellationToken cancellationToken = default);
    ValueTask<Guid?> DequeueAsync(CancellationToken cancellationToken);
}
