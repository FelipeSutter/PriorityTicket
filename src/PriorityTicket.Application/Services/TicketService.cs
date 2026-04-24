using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar tickets
/// </summary>
public class TicketService : ITicketService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly ITicketVariableRepository _ticketVariableRepository;
    private readonly IVariableRepository _variableRepository;
    private readonly IPrioritizationService _prioritizationService;
    private readonly ITicketPrioritizationQueue _prioritizationQueue;
    private readonly ITicketStatusLogRepository _ticketStatusLogRepository;

    public TicketService(
        ITicketRepository ticketRepository,
        ITicketVariableRepository ticketVariableRepository,
        IVariableRepository variableRepository,
        IPrioritizationService prioritizationService,
        ITicketPrioritizationQueue prioritizationQueue,
        ITicketStatusLogRepository ticketStatusLogRepository
    )
    {
        _ticketRepository = ticketRepository ?? throw new ArgumentNullException(nameof(ticketRepository));
        _ticketVariableRepository = ticketVariableRepository ?? throw new ArgumentNullException(nameof(ticketVariableRepository));
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
        _prioritizationService = prioritizationService ?? throw new ArgumentNullException(nameof(prioritizationService));
        _prioritizationQueue = prioritizationQueue ?? throw new ArgumentNullException(nameof(prioritizationQueue));
        _ticketStatusLogRepository = ticketStatusLogRepository ?? throw new ArgumentNullException(nameof(ticketStatusLogRepository));
    }

    /// <summary>
    /// Cria um novo ticket com variáveis associadas (retorna imediatamente, priorização é assíncrona)
    /// </summary>
    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request)
    {
        // Busca todas as variáveis de uma vez
        var variableIds = request.Variables.Select(tv => tv.VariableId).ToHashSet();
        var variablesDb = (await _variableRepository.GetByIdListAsync(variableIds)).ToDictionary(v => v.Id);

        // Valida se todas as variáveis existem e monta dicionário de pesos
        var variableWeights = new Dictionary<Guid, decimal>();
        decimal totalWeight = 0;

        foreach (var variableId in variableIds)
        {
            if (!variablesDb.TryGetValue(variableId, out var variable))
                throw new KeyNotFoundException($"Variável com ID '{variableId}' não encontrada.");

            variableWeights[variableId] = variable.Weight;
            totalWeight += variable.Weight;
        }

        // Valida se a soma dos pesos não ultrapassa 100%
        if (totalWeight > 1)
            throw new InvalidOperationException($"A soma dos pesos das variáveis ({totalWeight:P}) não pode ultrapassar 100%.");

        try
        {
            // Cria o ticket com status PendingPrioritization
            var ticketResponse = await _ticketRepository.CreateAsync(request);

            try
            {
                // Prepara dados para criar todas as variáveis do ticket em lote
                var ticketVariablesToCreate = request.Variables
                    .Select(tv => new CreateTicketVariableDto
                    {
                        TicketId = ticketResponse.Id,
                        VariableId = tv.VariableId,
                        Value = tv.Value,
                        Weight = variableWeights[tv.VariableId]
                    })
                    .ToList();

                // Cria todas as variáveis do ticket em uma única operação
                await _ticketVariableRepository.CreateBatchAsync(ticketVariablesToCreate);

                // Cria log do status inicial
                await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
                {
                    TicketId = ticketResponse.Id,
                    StatusId = (int)StatusEnum.PendingPrioritization
                });

                // Retorna o ticket com status PendingPrioritization
                var pendingTicket = await _ticketRepository.GetByIdAsync(ticketResponse.Id);

                _ = EnqueueTicketForPrioritization(pendingTicket!);

                return pendingTicket!;
            }
            catch (Exception ex)
            {
                // Rollback: deleta o ticket criado se houver erro ao criar as variáveis
                await _ticketRepository.DeleteAsync(ticketResponse.Id);
                throw new InvalidOperationException("Não foi possível criar o ticket. As variáveis não puderam ser associadas. O ticket foi removido.", ex);
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Não foi possível criar o ticket. Por favor, tente novamente.", ex);
        }
    }

    /// <summary>
    /// Prioriza um ticket baseado nas suas variáveis
    /// Este método é chamado pelo serviço hosted de priorização
    /// </summary>
    public async Task<TicketResponse> PrioritizeTicketAsync(TicketResponse ticketResponse)
    {

        // Coleta IDs das variáveis e busca todas de uma vez
        var variableIds = ticketResponse.Variables.Select(tv => tv.VariableId).Distinct();
        var variablesDb = (await _variableRepository.GetByIdListAsync(variableIds)).ToDictionary(v => v.Id);

        // Prepara dados para calcular o score
        var priorityVariables = ticketResponse.Variables
            .Select(ticketVar =>
            {
                var weightToUse = variablesDb.TryGetValue(ticketVar.VariableId, out var variable)
                    ? variable.Weight
                    : ticketVar.WeightApplied;

                return (value: (decimal)ticketVar.Value, weight: weightToUse);
            })
            .ToList();

        // Calcula o score de prioridade
        var priorityScore = _prioritizationService.CalculatePriorityScore(priorityVariables);

        // Obtém o nível de prioridade baseado no score
        var priorityLevel = _prioritizationService.GetPriorityLevel(priorityScore);

        // Atualiza o ticket com a prioridade calculada e muda o status para Open
        await _ticketRepository.UpdatePriorityAsync(ticketResponse.Id, priorityLevel, priorityScore, StatusEnum.Open);

        // Cria log do novo status
        await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
        {
            TicketId = ticketResponse.Id,
            StatusId = (int)StatusEnum.Open
        });

        // Recarrega e retorna o ticket com as informações atualizadas
        var prioritizedTicket = await _ticketRepository.GetByIdAsync(ticketResponse.Id);
        return prioritizedTicket!;
    }

    /// <summary>
    /// Obtém um ticket por ID
    /// </summary>
    public async Task<TicketResponse> GetByIdAsync(Guid id)
    {
        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        return ticket;
    }

    /// <summary>
    /// Obtém todos os tickets com paginação
    /// </summary>
    public async Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page = 1, int pageSize = 10)
    {
        if (page < 1)
            throw new ArgumentException("Página deve ser maior que 0.", nameof(page));
        if (pageSize < 1)
            throw new ArgumentException("PageSize deve ser maior que 0.", nameof(pageSize));

        return await _ticketRepository.GetAllAsync(page, pageSize);
    }

    /// <summary>
    /// Obtém tickets de um usuário com paginação
    /// </summary>
    public async Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));
        if (page < 1)
            throw new ArgumentException("Página deve ser maior que 0.", nameof(page));
        if (pageSize < 1)
            throw new ArgumentException("PageSize deve ser maior que 0.", nameof(pageSize));

        return await _ticketRepository.GetByUserIdAsync(userId, page, pageSize);
    }

    /// <summary>
    /// Atualiza um ticket
    /// </summary>
    public async Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request)
    {
        // Verifica se o ticket existe
        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        request.Id = id;
        await _ticketRepository.UpdateAsync(request);

        // Cria log do status atualizado
        await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
        {
            TicketId = id,
            StatusId = request.Status
        });

        // Retorna o ticket atualizado
        var updatedTicket = await _ticketRepository.GetByIdAsync(id);
        return updatedTicket!;
    }

    /// <summary>
    /// Reprioriza um ticket baseado nas variáveis atuais
    /// </summary>
    public async Task<TicketResponse> ReprioritizeAsync(Guid ticketId)
    {
        // Obtém o ticket
        var ticket = await _ticketRepository.GetByIdAsync(ticketId);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{ticketId}' não encontrado.");

        // Obtém as variáveis do ticket
        var ticketVariables = await _ticketVariableRepository.GetByTicketIdAsync(ticketId);
        if (!ticketVariables.Any())
            throw new InvalidOperationException("Ticket sem variáveis não pode ser repriorizado.");

        // Coleta IDs das variáveis e busca todas de uma vez
        var variableIds = ticketVariables.Select(tv => tv.VariableId).Distinct();
        var variablesDb = (await _variableRepository.GetByIdListAsync(variableIds)).ToDictionary(v => v.Id);

        // Prepara dados para calcular o score verificando mudanças de pesos
        var updatedVariables = ticketVariables
            .Select(ticketVar =>
            {
                var weightToUse = variablesDb.TryGetValue(ticketVar.VariableId, out var variable)
                    ? (variable.Weight != ticketVar.WeightApplied ? variable.Weight : ticketVar.WeightApplied)
                    : ticketVar.WeightApplied; // Se variável foi deletada, usa peso armazenado

                return (value: (decimal)ticketVar.Value, weight: weightToUse);
            })
            .ToList();

        // Calcula o novo score usando o serviço de priorização
        var newPriorityScore = _prioritizationService.CalculatePriorityScore(updatedVariables);
        var newPriorityLevel = _prioritizationService.GetPriorityLevel(newPriorityScore);

        // Atualiza o ticket com a nova prioridade e muda o status para Reprioritized
        await _ticketRepository.UpdatePriorityAsync(ticketId, newPriorityLevel, newPriorityScore, StatusEnum.Reprioritized);

        // Cria log do novo status
        await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
        {
            TicketId = ticketId,
            StatusId = (int)StatusEnum.Reprioritized
        });

        // Retorna o ticket repriorizado
        var updatedTicket = await _ticketRepository.GetByIdAsync(ticketId);
        return updatedTicket!;
    }

    /// <summary>
    /// Deleta um ticket
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        return await _ticketRepository.DeleteAsync(id);
    }

    private ValueTask EnqueueTicketForPrioritization(TicketResponse ticketResponse)
    {
        try
        {
            return _prioritizationQueue.EnqueueAsync(ticketResponse);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao enfileirar ticket: {ex.Message}");
            return default;
        }
    }
}
