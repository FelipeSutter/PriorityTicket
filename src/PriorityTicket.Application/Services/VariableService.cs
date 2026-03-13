using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar variáveis
/// </summary>
public class VariableService : IVariableService
{
    private readonly IVariableRepository _variableRepository;

    public VariableService(IVariableRepository variableRepository)
    {
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
    }

    /// <summary>
    /// Cria uma nova variável
    /// </summary>
    public async Task<VariableResponse> CreateAsync(CreateVariableRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Descrição é obrigatória.", nameof(request.Description));
        if (request.Weight <= 0 || request.Weight > 1)
            throw new ArgumentException("Peso deve estar entre 0 e 1.", nameof(request.Weight));

        // Verifica se o nome já existe
        var nameExists = await _variableRepository.NameExistsAsync(request.Name);
        if (nameExists)
            throw new InvalidOperationException($"Variável com nome '{request.Name}' já existe.");

        var result = await _variableRepository.CreateAsync(request);

        return result;
    }

    /// <summary>
    /// Obtém uma variável por ID
    /// </summary>
    public async Task<VariableResponse> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var variable = await _variableRepository.GetByIdAsync(id);
        if (variable == null)
            throw new KeyNotFoundException($"Variável com ID '{id}' não encontrada.");

        return variable;
    }

    /// <summary>
    /// Obtém todas as variáveis
    /// </summary>
    public async Task<IEnumerable<VariableResponse>> GetAllAsync()
    {
        var variables = await _variableRepository.GetAllAsync();
        return variables;
    }

    /// <summary>
    /// Atualiza uma variável
    /// </summary>
    public async Task<VariableResponse> UpdateAsync(Guid id, UpdateVariableRequest request)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Descrição é obrigatória.", nameof(request.Description));
        if (request.Weight <= 0 || request.Weight > 1)
            throw new ArgumentException("Peso deve estar entre 0 e 1.", nameof(request.Weight));

        // Obtém a variável existente
        var variable = await _variableRepository.GetByIdAsync(id);
        if (variable == null)
            throw new KeyNotFoundException($"Variável com ID '{id}' não encontrada.");

        // Verifica se o novo nome já existe em outra variável
        if (variable.Name != request.Name)
        {
            var nameExists = await _variableRepository.NameExistsAsync(request.Name);
            if (nameExists)
                throw new InvalidOperationException($"Variável com nome '{request.Name}' já existe.");
        }

        request.Id = id;
        await _variableRepository.UpdateAsync(request);

        // Retorna a variável atualizada
        var updatedVariable = await _variableRepository.GetByIdAsync(id);
        return updatedVariable ?? throw new InvalidOperationException("Falha ao atualizar variável.");
    }

    /// <summary>
    /// Deleta uma variável
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var variable = await _variableRepository.GetByIdAsync(id);
        if (variable == null)
            throw new KeyNotFoundException($"Variável com ID '{id}' não encontrada.");

        return await _variableRepository.DeleteAsync(id);
    }
}
