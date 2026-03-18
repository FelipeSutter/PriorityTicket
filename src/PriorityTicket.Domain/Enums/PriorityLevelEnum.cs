namespace PriorityTicket.Domain.Enums;

/// <summary>
/// Define os níveis de prioridade dos chamados
/// </summary>
public enum PriorityLevelEnum
{
    NotPrioritized = -1, // Para casos onde a prioridade ainda não foi calculada
    Low = 0,      // 0 - 2
    Medium = 1,   // 2 - 3.5
    High = 2,     // 3.5 - 4.5
    Critical = 3  // 4.5 - 5
}