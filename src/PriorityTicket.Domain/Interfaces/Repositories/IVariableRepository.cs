using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Repositório de variáveis. Todas as consultas consideram apenas variáveis ativas (deleted_at nulo).
/// </summary>
public interface IVariableRepository
{
    Task<VariableResponse> CreateAsync(CreateVariableRequest variable);
    Task<VariableResponse?> GetByIdAsync(Guid id);
    Task<IEnumerable<VariableResponse>> GetAllAsync();
    Task<IEnumerable<VariableResponse>> GetByIdListAsync(IEnumerable<Guid> ids);
    Task UpdateAsync(UpdateVariableRequest variable);

    /// <summary>
    /// Exclusão lógica (preenche deleted_at). A variável continua nos chamados já criados.
    /// </summary>
    Task<bool> DeleteAsync(Guid id);
    Task<bool> NameExistsAsync(string name, Guid? ignoreId = null);

    /// <summary>
    /// Soma dos pesos das variáveis ativas, opcionalmente ignorando uma variável (edição)
    /// </summary>
    Task<decimal> GetActiveWeightSumAsync(Guid? ignoreId = null);
}
