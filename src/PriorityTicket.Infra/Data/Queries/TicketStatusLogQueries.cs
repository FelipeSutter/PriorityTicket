using PriorityTicket.Domain.DTOs;
using System.Text;

namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com ticket status logs
/// </summary>
public static class TicketStatusLogQueries
{
    public static string CreateTicketStatusLog(CreateTicketStatusLogDto log)
    {
        var sb = new StringBuilder();

        sb.Append("INSERT INTO priority_ticket.tb_logs (ticket_id, status_id, created_at) VALUES");
        sb.Append($"('{log.TicketId}', '{log.StatusId}', '{DateTime.Now}')");
        sb.Append("RETURNING *;");

        return sb.ToString();
    }
}
