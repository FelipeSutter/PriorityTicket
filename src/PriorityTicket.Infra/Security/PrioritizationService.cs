using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Infra.Security;

/// <summary>
/// Serviço para cálculo de priorização de tickets baseado em soma ponderada
/// </summary>
public class PrioritizationService : IPrioritizationService
{
    /// <summary>
    /// Calcula o score de prioridade (0-5) baseado nas variáveis
    /// Fórmula: Score = ?(Valor × Peso)
    /// </summary>
    public decimal CalculatePriorityScore(List<(decimal value, decimal weight)> variables)
    {
        if (variables == null || variables.Count == 0)
            throw new ArgumentException("Variáveis são obrigatórias para calcular o score.", nameof(variables));

        decimal totalScore = 0;

        foreach (var (value, weight) in variables)
        {
            totalScore += value * weight;
        }

        // Garante que o score está entre 0 e 5
        totalScore = Math.Clamp(totalScore, 0m, 5m);

        return Math.Round(totalScore, 2);
    }

    /// <summary>
    /// Retorna o nível de prioridade baseado no score (0-5)
    /// Low (0-2), Medium (2-3.5), High (3.5-4.5), Critical (4.5-5)
    /// </summary>
    public PriorityLevelEnum GetPriorityLevel(decimal score)
    {
        if (score < 0 || score > 5)
            throw new ArgumentException("Score deve estar entre 0 e 5.", nameof(score));

        return score switch
        {
            >= 4.5m => PriorityLevelEnum.Critical,
            >= 3.5m => PriorityLevelEnum.High,
            >= 2m => PriorityLevelEnum.Medium,
            _ => PriorityLevelEnum.Low
        };
    }
}
