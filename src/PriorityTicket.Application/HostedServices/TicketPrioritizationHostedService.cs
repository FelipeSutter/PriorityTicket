using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.HostedServices;

/// <summary>
/// Serviço hosted que processa a fila de priorização de tickets
/// Herda de BackgroundService do .NET e executa continuamente em background
/// </summary>
public sealed class TicketPrioritizationHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TicketPrioritizationHostedService> _logger;

    public TicketPrioritizationHostedService(
        IServiceProvider serviceProvider,
        ILogger<TicketPrioritizationHostedService> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Método executado quando o serviço é iniciado
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Serviço de Priorização de Tickets iniciado.");

        try
        {
            await ProcessPrioritizationQueueAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Serviço de Priorização de Tickets cancelado.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro crítico no Serviço de Priorização de Tickets.");
            throw;
        }
    }

    /// <summary>
    /// Processa continuamente a fila de priorização de tickets
    /// </summary>
    private async Task ProcessPrioritizationQueueAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<ITicketPrioritizationQueue>();
        var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Aguarda um ticket da fila com timeout
                var ticketResponse = await queue.DequeueAsync(stoppingToken);

                // Se nenhum ticket disponível, aguarda um pouco antes de tentar novamente
                if (ticketResponse == null)
                {
                    await Task.Delay(1000, stoppingToken);
                    continue;
                }

                _logger.LogInformation($"Processando priorização do ticket: {ticketResponse.Id}");

                try
                {
                    // Chama o método de priorização do serviço
                    var prioritizedTicket = await ticketService.PrioritizeTicketAsync(ticketResponse);

                    _logger.LogInformation(
                        $"Ticket {ticketResponse.Id} priorizado com sucesso. " +
                        $"Nível: {prioritizedTicket.PriorityLevel}, Score: {prioritizedTicket.PriorityScore}");
                }
                catch (KeyNotFoundException ex)
                {
                    _logger.LogWarning(ex, $"Ticket {ticketResponse.Id} não encontrado. Ignorando.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Erro ao priorizar ticket {ticketResponse.Id}.");
                    // TODO: Implementar retry com DLQ (Dead Letter Queue)
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelamento solicitado, sair do loop
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar fila de priorização. Tentando novamente...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    /// <summary>
    /// Método executado quando o serviço é parado
    /// </summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Parando Serviço de Priorização de Tickets...");
        await base.StopAsync(cancellationToken);
    }
}
