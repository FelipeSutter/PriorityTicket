using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório das consultas agregadas dos dashboards
/// </summary>
public class DashboardRepository : IDashboardRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public DashboardRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    public Task<IEnumerable<StatusCountResponse>> CountByStatusAsync(int days)
        => _postgresRepository.GetAsync<StatusCountResponse>(DashboardQueries.CountByStatus, new { Days = days });

    public Task<IEnumerable<PriorityLevelCountResponse>> CountByPriorityLevelAsync(int days)
        => _postgresRepository.GetAsync<PriorityLevelCountResponse>(DashboardQueries.CountByPriorityLevel, new { Days = days });

    public Task<IEnumerable<StatusDurationResponse>> TimeInStatusAsync(int days)
        => _postgresRepository.GetAsync<StatusDurationResponse>(DashboardQueries.TimeInStatus, new { Days = days });

    public Task<IEnumerable<PriorityLevelTimingResponse>> TimeByPriorityLevelAsync(int days)
        => _postgresRepository.GetAsync<PriorityLevelTimingResponse>(DashboardQueries.TimeByPriorityLevel, new { Days = days });

    public Task<IEnumerable<TicketVariableScoreRow>> VariableScoresAsync(int days)
        => _postgresRepository.GetAsync<TicketVariableScoreRow>(DashboardQueries.VariableScores, new { Days = days });
}
