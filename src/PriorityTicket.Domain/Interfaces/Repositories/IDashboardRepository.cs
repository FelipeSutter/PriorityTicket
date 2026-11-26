using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

/// <summary>
/// Consultas agregadas dos dashboards (chamados abertos nos últimos <c>days</c> dias)
/// </summary>
public interface IDashboardRepository
{
    Task<IEnumerable<StatusCountResponse>> CountByStatusAsync(int days);
    Task<IEnumerable<PriorityLevelCountResponse>> CountByPriorityLevelAsync(int days);
    Task<IEnumerable<StatusDurationResponse>> TimeInStatusAsync(int days);
    Task<IEnumerable<PriorityLevelTimingResponse>> TimeByPriorityLevelAsync(int days);
    Task<IEnumerable<TicketVariableScoreRow>> VariableScoresAsync(int days);
}
