using System.Globalization;
using System.Text;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Exceptions;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Dashboards gerais (volume e tempos a partir do histórico de status) e comparação do modelo
/// ponderado com a matriz tradicional Impacto × Urgência. Somente Analista/Admin.
/// </summary>
public class DashboardService : IDashboardService
{
    /// <summary>
    /// "Todo o período" (100 anos)
    /// </summary>
    private const int AllPeriodDays = 36500;
    private const int MaxDays = 3650;

    private const string ImpactKey = "impacto";
    private const string UrgencyKey = "urgencia";

    private static readonly StatusEnum[] ActiveStatuses =
        { StatusEnum.PendingPrioritization, StatusEnum.Open, StatusEnum.InProgress, StatusEnum.Reprioritized };

    private static readonly StatusEnum[] ResolvedStatuses = { StatusEnum.Resolved, StatusEnum.Closed };

    /// <summary>
    /// Ordem de exibição do tempo em cada status (Fechado e Cancelado são finais e não têm duração)
    /// </summary>
    private static readonly StatusEnum[] TimedStatuses =
    {
        StatusEnum.PendingPrioritization, StatusEnum.Open, StatusEnum.InProgress, StatusEnum.Reprioritized, StatusEnum.Resolved
    };

    private static readonly PriorityLevelEnum[] Levels =
        { PriorityLevelEnum.Critical, PriorityLevelEnum.High, PriorityLevelEnum.Medium, PriorityLevelEnum.Low };

    private readonly IDashboardRepository _dashboardRepository;
    private readonly IVariableRepository _variableRepository;
    private readonly ITicketCacheService _cache;

    public DashboardService(IDashboardRepository dashboardRepository, IVariableRepository variableRepository, ITicketCacheService cache)
    {
        _dashboardRepository = dashboardRepository ?? throw new ArgumentNullException(nameof(dashboardRepository));
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<DashboardOverviewResponse> GetOverviewAsync(int? days, CurrentUser currentUser)
    {
        EnsureStaff(currentUser);
        var period = ResolveDays(days);

        // As alterações de chamados já invalidam o cache (mesma versão do cache de chamados)
        return (await _cache.GetOrCreateAsync($"dashboard:overview:d{period}", () => BuildOverviewAsync(days, period)))!;
    }

    public async Task<ModelComparisonResponse> GetModelComparisonAsync(int? days, CurrentUser currentUser)
    {
        EnsureStaff(currentUser);
        var period = ResolveDays(days);
        return (await _cache.GetOrCreateAsync($"dashboard:comparison:d{period}", () => BuildComparisonAsync(days, period)))!;
    }

    private async Task<DashboardOverviewResponse?> BuildOverviewAsync(int? days, int period)
    {
        var byStatus = (await _dashboardRepository.CountByStatusAsync(period)).ToDictionary(s => s.Status, s => s.Total);
        var byLevel = (await _dashboardRepository.CountByPriorityLevelAsync(period)).ToDictionary(l => l.PriorityLevel, l => l.Total);
        var timeInStatus = (await _dashboardRepository.TimeInStatusAsync(period)).ToDictionary(t => t.Status);
        var timing = (await _dashboardRepository.TimeByPriorityLevelAsync(period)).ToList();
        var timingByLevel = timing.ToDictionary(t => t.PriorityLevel);

        var resolved = timing.Sum(t => t.Resolved);
        double? averageResolution = resolved == 0
            ? null
            : timing.Where(t => t.AverageResolutionSeconds.HasValue).Sum(t => t.AverageResolutionSeconds!.Value * t.Resolved) / resolved;

        return new DashboardOverviewResponse
        {
            Days = days,
            TotalTickets = byStatus.Values.Sum(),
            ActiveTickets = ActiveStatuses.Sum(s => byStatus.GetValueOrDefault(s)),
            ResolvedTickets = ResolvedStatuses.Sum(s => byStatus.GetValueOrDefault(s)),
            AverageResolutionSeconds = averageResolution,
            ByStatus = Enum.GetValues<StatusEnum>()
                .Select(s => new StatusCountResponse { Status = s, Total = byStatus.GetValueOrDefault(s) })
                .ToList(),
            ByPriorityLevel = Levels.Append(PriorityLevelEnum.NotPrioritized)
                .Select(l => new PriorityLevelCountResponse { PriorityLevel = l, Total = byLevel.GetValueOrDefault(l) })
                .ToList(),
            TimeInStatus = TimedStatuses
                .Where(timeInStatus.ContainsKey)
                .Select(s => timeInStatus[s])
                .ToList(),
            TimeByPriorityLevel = Levels
                .Select(l => timingByLevel.TryGetValue(l, out var t) ? t : new PriorityLevelTimingResponse { PriorityLevel = l })
                .ToList()
        };
    }

    private async Task<ModelComparisonResponse?> BuildComparisonAsync(int? days, int period)
    {
        var response = new ModelComparisonResponse
        {
            Days = days,
            Matrix = Enumerable.Range(0, 4).Select(_ => Enumerable.Repeat(0, 4).ToList()).ToList()
        };

        // A matriz tradicional usa só as variáveis "Impacto" e "Urgência" (identificadas pelo nome)
        var variables = (await _variableRepository.GetAllAsync()).ToList();
        response.ImpactVariableName = variables.FirstOrDefault(v => Normalize(v.Name) == ImpactKey)?.Name;
        response.UrgencyVariableName = variables.FirstOrDefault(v => Normalize(v.Name) == UrgencyKey)?.Name;

        if (response.ImpactVariableName is null || response.UrgencyVariableName is null)
        {
            response.Available = false;
            response.Message = "Para comparar com a matriz tradicional, mantenha cadastradas as variáveis “Impacto” e “Urgência”.";
            return response;
        }

        response.Available = true;

        var tickets = (await _dashboardRepository.VariableScoresAsync(period)).GroupBy(r => r.TicketId);
        var divergences = new List<(int Gap, ModelDivergenceResponse Item)>();

        foreach (var ticket in tickets)
        {
            var notes = ticket.ToList();
            var impact = notes.FirstOrDefault(n => Normalize(n.VariableName) == ImpactKey);
            var urgency = notes.FirstOrDefault(n => Normalize(n.VariableName) == UrgencyKey);
            if (impact is null || urgency is null)
                continue;

            var first = notes[0];
            var weighted = (PriorityLevelEnum)first.PriorityLevel;
            var matrix = MatrixLevel(impact.Value, urgency.Value);

            response.ComparedTickets++;
            response.Matrix[(int)weighted][(int)matrix]++;

            if (weighted == matrix)
            {
                response.AgreementCount++;
                continue;
            }

            if (weighted > matrix) response.WeightedHigher++;
            else response.WeightedLower++;

            var others = notes.Where(n => n != impact && n != urgency).ToList();
            divergences.Add((Math.Abs((int)weighted - (int)matrix), new ModelDivergenceResponse
            {
                TicketId = first.TicketId,
                TicketName = first.TicketName,
                WeightedLevel = weighted,
                WeightedScore = first.PriorityScore,
                MatrixLevel = matrix,
                Impact = impact.Value,
                Urgency = urgency.Value,
                Reason = Explain(weighted > matrix, others)
            }));
        }

        response.AgreementPercent = response.ComparedTickets == 0
            ? 0
            : Math.Round(100.0 * response.AgreementCount / response.ComparedTickets, 1);

        response.Divergences = divergences
            .OrderByDescending(d => d.Gap)
            .ThenByDescending(d => d.Item.WeightedLevel)
            .ThenByDescending(d => d.Item.WeightedScore)
            .Select(d => d.Item)
            .ToList();

        return response;
    }

    /// <summary>
    /// Matriz tradicional (estilo ITIL) com notas de 1 a 5:
    /// Impacto + Urgência ≥ 9 Crítica, ≥ 7 Alta, ≥ 5 Média, senão Baixa
    /// </summary>
    public static PriorityLevelEnum MatrixLevel(int impact, int urgency) => (impact + urgency) switch
    {
        >= 9 => PriorityLevelEnum.Critical,
        >= 7 => PriorityLevelEnum.High,
        >= 5 => PriorityLevelEnum.Medium,
        _ => PriorityLevelEnum.Low
    };

    /// <summary>
    /// Explica a divergência pelas variáveis que a matriz ignora: notas altas (≥ 4) sobem o score,
    /// notas baixas (≤ 2) descem
    /// </summary>
    private static string Explain(bool weightedHigher, IReadOnlyCollection<TicketVariableScoreRow> others)
    {
        var relevant = others
            .Where(n => weightedHigher ? n.Value >= 4 : n.Value <= 2)
            .Select(n => $"{n.VariableName} {n.Value}")
            .ToList();

        if (relevant.Count == 0)
            return weightedHigher
                ? "Os pesos das variáveis elevaram o score acima da faixa da matriz."
                : "Os pesos das variáveis reduziram o score abaixo da faixa da matriz.";

        var list = relevant.Count == 1 ? relevant[0] : string.Join(", ", relevant.Take(relevant.Count - 1)) + " e " + relevant[^1];
        var verb = weightedHigher
            ? (relevant.Count == 1 ? "elevou" : "elevaram")
            : (relevant.Count == 1 ? "reduziu" : "reduziram");
        return $"{list} {verb} o score.";
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }
        return builder.ToString();
    }

    private static int ResolveDays(int? days)
    {
        if (days is null)
            return AllPeriodDays;
        if (days < 1 || days > MaxDays)
            throw new ArgumentException($"O período deve estar entre 1 e {MaxDays} dias.");
        return days.Value;
    }

    private static void EnsureStaff(CurrentUser currentUser)
    {
        if (!currentUser.IsStaff)
            throw new ForbiddenAccessException("Somente analistas e administradores podem ver os dashboards.");
    }
}
