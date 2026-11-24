namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com logs de status (todas parametrizadas)
/// </summary>
public static class TicketStatusLogQueries
{
    /// <summary>
    /// Encerra o log do status atual e registra o novo status
    /// </summary>
    public const string CloseCurrentAndCreate = @"
        UPDATE priority_ticket.tb_logs
        SET ended_at = NOW()
        WHERE ticket_id = @TicketId AND ended_at IS NULL;

        INSERT INTO priority_ticket.tb_logs (ticket_id, status_id)
        VALUES (@TicketId, @StatusId);";
}
