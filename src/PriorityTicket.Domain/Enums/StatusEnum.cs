namespace PriorityTicket.Domain.Enums;

/// <summary>
/// Define os status possíveis de um chamado
/// </summary>
public enum StatusEnum
{
    PendingPrioritization = 0,
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,
    Cancelled = 5,
    Reprioritized = 6
}