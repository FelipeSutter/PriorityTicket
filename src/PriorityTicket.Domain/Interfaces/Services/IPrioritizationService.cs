using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Contrato para o serviço de priorização de tickets
/// </summary>
public interface IPrioritizationService
{
    /// <summary>
    /// Calcula o score de prioridade baseado nas variáveis
    /// Fórmula: Score = ?(Valor × Peso)
    /// </summary>
    decimal CalculatePriorityScore(List<(decimal value, decimal weight)> variables);

    /// <summary>
    /// Retorna o nível de prioridade baseado no score (0-5)
    /// </summary>
    PriorityLevelEnum GetPriorityLevel(decimal score);
}
