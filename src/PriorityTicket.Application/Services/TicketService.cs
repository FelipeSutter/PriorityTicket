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

    public TicketService(
        ITicketRepository ticketRepository,
        ITicketVariableRepository ticketVariableRepository,
        IVariableRepository variableRepository,
        IPrioritizationService prioritizationService
    )
    {
        _ticketRepository = ticketRepository ?? throw new ArgumentNullException(nameof(ticketRepository));
        _ticketVariableRepository = ticketVariableRepository ?? throw new ArgumentNullException(nameof(ticketVariableRepository));
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
        _prioritizationService = prioritizationService ?? throw new ArgumentNullException(nameof(prioritizationService));
    }

    /// <summary>
    /// Cria um novo ticket com variáveis associadas (com transação e rollback em caso de erro)
    /// </summary>
    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Descrição é obrigatória.", nameof(request.Description));
        if (request.UserId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(request.UserId));
        if (request.Variables == null || request.Variables.Count == 0)
            throw new ArgumentException("Pelo menos uma variável é obrigatória.", nameof(request.Variables));

        // Valida IDs das variáveis e coleta seus IDs únicos
        var variableIds = new HashSet<Guid>();
        foreach (var ticketVar in request.Variables)
        {
            if (ticketVar.VariableId == Guid.Empty)
                throw new ArgumentException("VariableId é obrigatório.", nameof(ticketVar.VariableId));
            if (ticketVar.Value < 1 || ticketVar.Value > 5)
                throw new ArgumentException("Valor deve estar entre 1 e 5.", nameof(ticketVar.Value));

            variableIds.Add(ticketVar.VariableId);
        }

        // Busca todas as variáveis de uma vez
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
            // Cria o ticket (com status PendingPrioritization e priorityLevel NotPrioritized)
            // Aqui depois vai ficar o envio para a fila como pendente de priorização e o processamento assíncrono vai calcular a prioridade e atualizar o ticket
            // Através do worker / HostedService que vai consumir a fila e processar os tickets pendentes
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

                // Prepara dados para calcular o score usando lista de tuplas
                var priorityVariables = ticketVariablesToCreate
                    .Select(tv => (value: (decimal)tv.Value, weight: tv.Weight))
                    .ToList();

                // Calcula o score de prioridade usando o serviço de priorização
                var priorityScore = _prioritizationService.CalculatePriorityScore(priorityVariables);

                // Obtém o nível de prioridade baseado no score
                var priorityLevel = _prioritizationService.GetPriorityLevel(priorityScore);

                // Atualiza o ticket com a prioridade calculada e muda o status para Open
                await _ticketRepository.UpdatePriorityAsync(ticketResponse.Id, priorityLevel, priorityScore, StatusEnum.Open);

                // Recarrega o ticket com as informações atualizadas
                var finalTicket = await _ticketRepository.GetByIdAsync(ticketResponse.Id);
                return finalTicket!;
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
    /// Obtém um ticket por ID
    /// </summary>
    public async Task<TicketResponse> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        return ticket;
    }

    /// <summary>
    /// Obtém todos os tickets
    /// </summary>
    public async Task<IEnumerable<TicketResponse>> GetAllAsync()
    {
        var tickets = await _ticketRepository.GetAllAsync();
        return tickets;
    }

    /// <summary>
    /// Obtém tickets de um usuário
    /// </summary>
    public async Task<IEnumerable<TicketResponse>> GetByUserIdAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));

        var tickets = await _ticketRepository.GetByUserIdAsync(userId);
        return tickets;
    }

    /// <summary>
    /// Atualiza um ticket
    /// </summary>
    public async Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Descrição é obrigatória.", nameof(request.Description));

        // Verifica se o ticket existe
        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        request.Id = id;
        await _ticketRepository.UpdateAsync(request);

        // Retorna o ticket atualizado
        var updatedTicket = await _ticketRepository.GetByIdAsync(id);
        return updatedTicket!;
    }

    /// <summary>
    /// Reprioriza um ticket baseado nas variáveis atuais
    /// </summary>
    public async Task<TicketResponse> ReprioritizeAsync(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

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

        // Retorna o ticket repriorizado
        var updatedTicket = await _ticketRepository.GetByIdAsync(ticketId);
        return updatedTicket!;
    }

    /// <summary>
    /// Deleta um ticket
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var ticket = await _ticketRepository.GetByIdAsync(id);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

        return await _ticketRepository.DeleteAsync(id);
    }
}
