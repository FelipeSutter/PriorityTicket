using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar variáveis
/// </summary>
public class VariableService : IVariableService
{
    private const decimal MaxTotalWeight = 1m;

    private readonly IVariableRepository _variableRepository;
    private readonly ITicketCacheService _ticketCache;

    public VariableService(IVariableRepository variableRepository, ITicketCacheService ticketCache)
    {
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
        _ticketCache = ticketCache ?? throw new ArgumentNullException(nameof(ticketCache));
    }

    /// <summary>
    /// Cria uma variável. A soma dos pesos das variáveis ativas não pode passar de 1.0.
    /// </summary>
    public async Task<VariableResponse> CreateAsync(CreateVariableRequest request)
    {
        request.Name = request.Name.Trim();
        request.Description = request.Description.Trim();

        if (await _variableRepository.NameExistsAsync(request.Name))
            throw new InvalidOperationException($"Variável com nome '{request.Name}' já existe.");

        await EnsureWeightAvailableAsync(request.Weight);

        return await _variableRepository.CreateAsync(request);
    }

    public async Task<VariableResponse> GetByIdAsync(Guid id)
        => await _variableRepository.GetByIdAsync(id)
           ?? throw new KeyNotFoundException($"Variável com ID '{id}' não encontrada.");

    public Task<IEnumerable<VariableResponse>> GetAllAsync() => _variableRepository.GetAllAsync();

    /// <summary>
    /// Atualiza uma variável. Chamados já criados mantêm o peso aplicado na criação
    /// (o novo peso só é usado em novos chamados e na repriorização).
    /// </summary>
    public async Task<VariableResponse> UpdateAsync(Guid id, UpdateVariableRequest request)
    {
        await GetByIdAsync(id);

        request.Name = request.Name.Trim();
        request.Description = request.Description.Trim();

        if (await _variableRepository.NameExistsAsync(request.Name, ignoreId: id))
            throw new InvalidOperationException($"Variável com nome '{request.Name}' já existe.");

        await EnsureWeightAvailableAsync(request.Weight, ignoreId: id);

        request.Id = id;
        await _variableRepository.UpdateAsync(request);

        // O nome da variável aparece no detalhe dos chamados
        await _ticketCache.InvalidateAsync();

        return await GetByIdAsync(id);
    }

    /// <summary>
    /// Exclusão lógica: a variável some da criação de novos chamados, mas continua nos chamados já criados
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        await GetByIdAsync(id);
        var deleted = await _variableRepository.DeleteAsync(id);

        // O detalhe dos chamados marca a variável como excluída
        await _ticketCache.InvalidateAsync();
        return deleted;
    }

    private async Task EnsureWeightAvailableAsync(decimal weight, Guid? ignoreId = null)
    {
        var othersSum = await _variableRepository.GetActiveWeightSumAsync(ignoreId);
        var available = MaxTotalWeight - othersSum;

        if (weight > available)
            throw new InvalidOperationException(
                $"A soma dos pesos das variáveis não pode ultrapassar 1.00. Peso disponível: {Math.Max(available, 0):0.00}.");
    }
}
