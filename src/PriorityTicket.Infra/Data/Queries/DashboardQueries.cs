namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries dos dashboards (todas parametrizadas). O período considera os chamados abertos
/// nos últimos @Days dias (created_at), no fuso da sessão do banco.
/// </summary>
public static class DashboardQueries
{
    private const string PeriodTickets = @"
        WITH tk AS (
            SELECT id, name, status, priority_level, priority_score, created_at
            FROM priority_ticket.tb_ticket
            WHERE created_at >= NOW() - make_interval(days => @Days)
        )";

    /// <summary>
    /// Quantidade de chamados do período por status
    /// </summary>
    public const string CountByStatus = PeriodTickets + @"
        SELECT status, COUNT(*)::int AS total
        FROM tk
        GROUP BY status;";

    /// <summary>
    /// Quantidade de chamados do período por nível de prioridade
    /// </summary>
    public const string CountByPriorityLevel = PeriodTickets + @"
        SELECT priority_level, COUNT(*)::int AS total
        FROM tk
        GROUP BY priority_level;";

    /// <summary>
    /// Tempo médio em cada status: só registros do histórico já encerrados (ended_at preenchido)
    /// </summary>
    public const string TimeInStatus = PeriodTickets + @"
        SELECT l.status_id AS status,
               AVG(EXTRACT(EPOCH FROM (l.ended_at - l.created_at)))::float8 AS average_seconds,
               COUNT(*)::int AS samples
        FROM priority_ticket.tb_logs l
        JOIN tk ON tk.id = l.ticket_id
        WHERE l.ended_at IS NOT NULL
        GROUP BY l.status_id;";

    /// <summary>
    /// Tempos por nível. 1º atendimento = primeira entrada em "Em progresso" (2).
    /// Resolução = última entrada em "Resolvido" (3) ou, sem ela, a entrada em "Fechado" (4);
    /// só conta para chamados que estão resolvidos ou fechados agora.
    /// </summary>
    public const string TimeByPriorityLevel = PeriodTickets + @",
        timing AS (
            SELECT tk.priority_level,
                   EXTRACT(EPOCH FROM (
                       (SELECT MIN(l.created_at) FROM priority_ticket.tb_logs l
                        WHERE l.ticket_id = tk.id AND l.status_id = 2) - tk.created_at))::float8 AS first_response_seconds,
                   CASE WHEN tk.status IN (3, 4) THEN
                       EXTRACT(EPOCH FROM (COALESCE(
                           (SELECT MAX(l.created_at) FROM priority_ticket.tb_logs l
                            WHERE l.ticket_id = tk.id AND l.status_id = 3),
                           (SELECT MIN(l.created_at) FROM priority_ticket.tb_logs l
                            WHERE l.ticket_id = tk.id AND l.status_id = 4)) - tk.created_at))::float8
                   END AS resolution_seconds
            FROM tk
        )
        SELECT priority_level,
               COUNT(*)::int AS tickets,
               AVG(first_response_seconds)::float8 AS average_first_response_seconds,
               AVG(resolution_seconds)::float8 AS average_resolution_seconds,
               COUNT(resolution_seconds)::int AS resolved
        FROM timing
        GROUP BY priority_level;";

    /// <summary>
    /// Notas de todas as variáveis dos chamados já priorizados do período (base da comparação de modelos)
    /// </summary>
    public const string VariableScores = PeriodTickets + @"
        SELECT tk.id AS ticket_id, tk.name AS ticket_name, tk.priority_level, tk.priority_score, tk.created_at,
               v.name AS variable_name, tv.value
        FROM tk
        JOIN priority_ticket.tb_ticket_variables tv ON tv.ticket_id = tk.id
        JOIN priority_ticket.tb_variables v ON v.id = tv.variable_id
        WHERE tk.priority_level >= 0
        ORDER BY tk.created_at, v.weight DESC, v.name;";
}
