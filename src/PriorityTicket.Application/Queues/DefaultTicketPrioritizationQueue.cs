using PriorityTicket.Domain.Interfaces.Services;
using System.Threading.Channels;

namespace PriorityTicket.Application.Queues;

/// <summary>
/// Fila em memória de priorização usando Channel&lt;T&gt;. Guarda apenas o ID do ticket:
/// o worker relê os dados atualizados do banco antes de priorizar.
/// </summary>
public sealed class DefaultTicketPrioritizationQueue : ITicketPrioritizationQueue
{
    private readonly Channel<Guid> _queue;

    /// <param name="capacity">Capacidade máxima da fila (padrão: 1000)</param>
    public DefaultTicketPrioritizationQueue(int capacity = 1000)
    {
        _queue = Channel.CreateBounded<Guid>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        });
    }

    public ValueTask EnqueueAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId não pode ser vazio.", nameof(ticketId));

        return _queue.Writer.WriteAsync(ticketId, cancellationToken);
    }

    public async ValueTask<Guid?> DequeueAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _queue.Reader.ReadAsync(cancellationToken);
        }
        catch (ChannelClosedException)
        {
            return null;
        }
    }
}
