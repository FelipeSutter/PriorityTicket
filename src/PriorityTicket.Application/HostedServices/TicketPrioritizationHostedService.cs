using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.HostedServices;

/// <summary>
/// Serviço hosted que processa a fila de priorização de tickets.
/// Na inicialização, reenfileira os chamados que ficaram pendentes (ex.: API reiniciada),
/// já que a fila é em memória.
/// </summary>
public sealed class TicketPrioritizationHostedService : BackgroundService
{
    private const int MaxAttempts = 3;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITicketPrioritizationQueue _queue;
    private readonly ILogger<TicketPrioritizationHostedService> _logger;

    public TicketPrioritizationHostedService(
        IServiceScopeFactory scopeFactory,
        ITicketPrioritizationQueue queue,
        ILogger<TicketPrioritizationHostedService> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Serviço de Priorização de Tickets iniciado.");

        await RequeuePendingTicketsAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            Guid? ticketId;
            try
            {
                ticketId = await _queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (ticketId is null)
                break;

            await ProcessWithRetryAsync(ticketId.Value, stoppingToken);
        }

        _logger.LogInformation("Serviço de Priorização de Tickets finalizado.");
    }

    /// <summary>
    /// Processa um ticket com até 3 tentativas. Em caso de falha definitiva o chamado continua
    /// como "Pendente priorização" e será reenfileirado na próxima inicialização da API.
    /// </summary>
    private async Task ProcessWithRetryAsync(Guid ticketId, CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                // Um scope por item: os serviços scoped não ficam presos ao tempo de vida do worker
                using var scope = _scopeFactory.CreateScope();
                var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

                var ticket = await ticketService.PrioritizeTicketAsync(ticketId);
                _logger.LogInformation("Ticket {TicketId} priorizado. Nível: {Level}, Score: {Score}",
                    ticketId, ticket.PriorityLevel, ticket.PriorityScore);
                return;
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning("Ticket {TicketId} não encontrado (provavelmente excluído). Ignorando.", ticketId);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Erro ao priorizar ticket {TicketId} (tentativa {Attempt}/{Max}).", ticketId, attempt, MaxAttempts);
                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt), stoppingToken);
            }
        }
    }

    private async Task RequeuePendingTicketsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<ITicketRepository>();
            var page = 1;
            const int pageSize = 100;
            var filter = new TicketFilter { Status = StatusEnum.PendingPrioritization };

            while (!stoppingToken.IsCancellationRequested)
            {
                var result = await repository.GetPagedAsync(page, pageSize, filter);
                foreach (var ticket in result.Data)
                    await _queue.EnqueueAsync(ticket.Id, stoppingToken);

                if (!result.HasNextPage)
                {
                    if (result.TotalItems > 0)
                        _logger.LogInformation("{Count} ticket(s) pendente(s) reenfileirado(s).", result.TotalItems);
                    break;
                }

                page++;
            }
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Não foi possível reenfileirar os tickets pendentes.");
        }
    }
}
