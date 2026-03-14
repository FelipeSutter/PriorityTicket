using PriorityTicket.Domain.DTOs;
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
    /// Cria um novo ticket com variáveis associadas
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

        // Valida se todas as variáveis existem e coleta seus pesos
        var variables = new List<(decimal value, decimal weight)>();
        decimal totalWeight = 0;

        foreach (var ticketVar in request.Variables)
        {
            if (ticketVar.VariableId == Guid.Empty)
                throw new ArgumentException("VariableId é obrigatório.", nameof(ticketVar.VariableId));
            if (ticketVar.Value < 1 || ticketVar.Value > 5)
                throw new ArgumentException("Valor deve estar entre 1 e 5.", nameof(ticketVar.Value));

            var variable = await _variableRepository.GetByIdAsync(ticketVar.VariableId);
            if (variable == null)
                throw new KeyNotFoundException($"Variável com ID '{ticketVar.VariableId}' não encontrada.");

            totalWeight += variable.Weight;
            variables.Add((ticketVar.Value, variable.Weight));
        }

        // Valida se a soma dos pesos não ultrapassa 100%
        if (totalWeight > 1)
            throw new InvalidOperationException($"A soma dos pesos das variáveis ({totalWeight:P}) não pode ultrapassar 100%.");

        // Cria o ticket
        var ticketResponse = await _ticketRepository.CreateAsync(request);

        // Cria as variáveis do ticket
        foreach (var ticketVar in request.Variables)
        {
            var variable = await _variableRepository.GetByIdAsync(ticketVar.VariableId);
            await _ticketVariableRepository.CreateAsync(ticketResponse.Id, ticketVar.VariableId, ticketVar.Value, variable!.Weight);
        }

        // Calcula o score de prioridade usando o serviço de priorização
        var priorityScore = _prioritizationService.CalculatePriorityScore(variables);

        // Obtém o nível de prioridade baseado no score
        var priorityLevel = _prioritizationService.GetPriorityLevel(priorityScore);

        // Atualiza o ticket com a prioridade calculada
        await _ticketRepository.UpdatePriorityAsync(ticketResponse.Id, priorityLevel, priorityScore);

        // Recarrega o ticket com as informações atualizadas
        var finalTicket = await _ticketRepository.GetByIdAsync(ticketResponse.Id);
        return finalTicket!;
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

        // Prepara as variáveis com seus pesos atualizados para recalcular o score
        var updatedVariables = new List<(decimal value, decimal weight)>();

        foreach (var ticketVar in ticketVariables)
        {
            // Busca a variável atual no banco para verificar se houve mudanças
            var variable = await _variableRepository.GetByIdAsync(ticketVar.VariableId);
            
            if (variable != null)
            {
                // Se o peso mudou, usa o novo peso; caso contrário, usa o peso armazenado
                var weightToUse = variable.Weight != ticketVar.WeightApplied ? variable.Weight : ticketVar.WeightApplied;
                updatedVariables.Add((ticketVar.Value, weightToUse));
            }
            else
            {
                // Se a variável foi deletada, usa o peso armazenado
                updatedVariables.Add((ticketVar.Value, ticketVar.WeightApplied));
            }
        }

        // Calcula o novo score usando o serviço de priorização
        var newPriorityScore = _prioritizationService.CalculatePriorityScore(updatedVariables);
        var newPriorityLevel = _prioritizationService.GetPriorityLevel(newPriorityScore);

        // Atualiza o ticket com a nova prioridade
        await _ticketRepository.UpdatePriorityAsync(ticketId, newPriorityLevel, newPriorityScore);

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
