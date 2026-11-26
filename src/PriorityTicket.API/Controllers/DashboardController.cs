using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Dashboards (Analista/Admin). <c>days</c> = período em dias (1 a 3650); sem ele, todo o período.
/// </summary>
[Authorize(Roles = "Analyst,Admin")]
public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ITokenContextService _tokenContextService;

    public DashboardController(IDashboardService dashboardService, ITokenContextService tokenContextService)
    {
        _dashboardService = dashboardService ?? throw new ArgumentNullException(nameof(dashboardService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
    }

    /// <summary>
    /// Dashboards gerais: volume por status e nível, tempo médio em cada status e tempos por nível
    /// </summary>
    [HttpGet("overview")]
    public async Task<ActionResult<DashboardOverviewResponse>> GetOverview([FromQuery] int? days = null)
        => Ok(await _dashboardService.GetOverviewAsync(days, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Comparação do modelo ponderado com a matriz tradicional Impacto × Urgência
    /// </summary>
    [HttpGet("model-comparison")]
    public async Task<ActionResult<ModelComparisonResponse>> GetModelComparison([FromQuery] int? days = null)
        => Ok(await _dashboardService.GetModelComparisonAsync(days, _tokenContextService.GetCurrentUser()));
}
