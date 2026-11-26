using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Dashboards (somente Analista/Admin). <c>days</c> = período em dias; null = todo o período.
/// </summary>
public interface IDashboardService
{
    Task<DashboardOverviewResponse> GetOverviewAsync(int? days, CurrentUser currentUser);
    Task<ModelComparisonResponse> GetModelComparisonAsync(int? days, CurrentUser currentUser);
}
