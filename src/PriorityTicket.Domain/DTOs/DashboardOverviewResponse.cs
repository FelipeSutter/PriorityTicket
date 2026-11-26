using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// Dashboards gerais: volume e tempos dos chamados abertos no período
/// </summary>
public class DashboardOverviewResponse
{
    /// <summary>
    /// Período em dias (null = todo o período)
    /// </summary>
    public int? Days { get; set; }

    /// <summary>
    /// Chamados abertos no período
    /// </summary>
    public int TotalTickets { get; set; }

    /// <summary>
    /// Dos chamados do período, os que ainda estão em atendimento (Pendente, Aberto, Em progresso, Repriorizado)
    /// </summary>
    public int ActiveTickets { get; set; }

    /// <summary>
    /// Dos chamados do período, os resolvidos ou fechados
    /// </summary>
    public int ResolvedTickets { get; set; }

    /// <summary>
    /// Tempo médio da abertura até a resolução, em segundos (null = nenhum chamado resolvido)
    /// </summary>
    public double? AverageResolutionSeconds { get; set; }

    public List<StatusCountResponse> ByStatus { get; set; } = new();
    public List<PriorityLevelCountResponse> ByPriorityLevel { get; set; } = new();

    /// <summary>
    /// Tempo médio que os chamados ficam em cada status antes de mudar (histórico de status)
    /// </summary>
    public List<StatusDurationResponse> TimeInStatus { get; set; } = new();

    /// <summary>
    /// Tempo médio até o 1º atendimento e até a resolução, por nível de prioridade
    /// </summary>
    public List<PriorityLevelTimingResponse> TimeByPriorityLevel { get; set; } = new();
}

public class StatusCountResponse
{
    public StatusEnum Status { get; set; }
    public int Total { get; set; }
}

public class PriorityLevelCountResponse
{
    public PriorityLevelEnum PriorityLevel { get; set; }
    public int Total { get; set; }
}

public class StatusDurationResponse
{
    public StatusEnum Status { get; set; }

    /// <summary>
    /// Média de (fim − início) dos registros do histórico já encerrados, em segundos
    /// </summary>
    public double AverageSeconds { get; set; }

    /// <summary>
    /// Quantidade de registros usados na média
    /// </summary>
    public int Samples { get; set; }
}

public class PriorityLevelTimingResponse
{
    public PriorityLevelEnum PriorityLevel { get; set; }
    public int Tickets { get; set; }

    /// <summary>
    /// Média da abertura até o primeiro "Em progresso", em segundos (null = nenhum chamado atendido)
    /// </summary>
    public double? AverageFirstResponseSeconds { get; set; }

    /// <summary>
    /// Média da abertura até a resolução, em segundos (null = nenhum chamado resolvido)
    /// </summary>
    public double? AverageResolutionSeconds { get; set; }

    /// <summary>
    /// Chamados do nível resolvidos ou fechados (base da média de resolução)
    /// </summary>
    public int Resolved { get; set; }
}
