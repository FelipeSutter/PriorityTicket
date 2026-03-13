using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Contrato para o serviço de aplicação de variáveis
/// </summary>
public interface IVariableService
{
    Task<VariableResponse> CreateAsync(CreateVariableRequest request);
    Task<VariableResponse> GetByIdAsync(Guid id);
    Task<IEnumerable<VariableResponse>> GetAllAsync();
    Task<VariableResponse> UpdateAsync(Guid id, UpdateVariableRequest request);
    Task<bool> DeleteAsync(Guid id);
}
