using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Contrato para o repositório de variáveis
/// </summary>
public interface IVariableRepository
{
    Task<VariableResponse> CreateAsync(CreateVariableRequest variable);
    Task<VariableResponse?> GetByIdAsync(Guid id);
    Task<IEnumerable<VariableResponse>> GetAllAsync();
    Task<IEnumerable<VariableResponse>> GetByIdListAsync(IEnumerable<Guid> ids);
    Task UpdateAsync(UpdateVariableRequest variable);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> NameExistsAsync(string name);
}
