namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com logs de status (todas parametrizadas)
/// </summary>
public static class TicketStatusLogQueries
{
    /// <summary>
    /// Encerra o log do status atual e registra o novo status com quem fez a mudança
    /// </summary>
    public const string CloseCurrentAndCreate = @"
        UPDATE priority_ticket.tb_logs
        SET ended_at = NOW()
        WHERE ticket_id = @TicketId AND ended_at IS NULL;

        INSERT INTO priority_ticket.tb_logs (ticket_id, status_id, user_id)
        VALUES (@TicketId, @StatusId, @UserId);";

    /// <summary>
    /// Histórico do chamado com o nome de quem fez cada mudança
    /// </summary>
    public const string GetByTicketId = @"
        SELECT l.id, l.ticket_id, l.status_id AS status, l.user_id, u.name AS user_name, l.created_at, l.ended_at
        FROM priority_ticket.tb_logs l
        LEFT JOIN priority_ticket.tb_user u ON u.id = l.user_id
        WHERE l.ticket_id = @TicketId
        ORDER BY l.created_at ASC, l.ended_at ASC NULLS LAST;";
}
