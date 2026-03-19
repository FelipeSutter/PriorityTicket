using System.Threading.Channels;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Queues;

/// <summary>
/// Implementação padrão da fila de priorização de tickets usando Channel<T>
/// </summary>
public sealed class DefaultTicketPrioritizationQueue : ITicketPrioritizationQueue
{
    private readonly Channel<TicketResponse> _queue;

    /// <summary>
    /// Inicializa uma nova instância da fila de priorização
    /// </summary>
    /// <param name="capacity">Capacidade máxima da fila (padrão: 1000)</param>
    public DefaultTicketPrioritizationQueue(int capacity = 1000)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        };
        _queue = Channel.CreateBounded<TicketResponse>(options);
    }

    /// <summary>
    /// Enfileira um ticket para priorização assíncrona
    /// </summary>
    public async ValueTask EnqueueAsync(TicketResponse ticketResponse, CancellationToken cancellationToken = default)
    {
        if (ticketResponse == null)
            throw new ArgumentException("TicketResponse não pode estar vazio.", nameof(ticketResponse));

        await _queue.Writer.WriteAsync(ticketResponse, cancellationToken);
    }

    /// <summary>
    /// Remove um ticket da fila de priorização
    /// </summary>
    public async ValueTask<TicketResponse?> DequeueAsync(CancellationToken cancellationToken)
    {
        try
        {
            var ticketResponse = await _queue.Reader.ReadAsync(cancellationToken);
            return ticketResponse;
        }
        catch (ChannelClosedException)
        {
            return null;
        }
    }
}
