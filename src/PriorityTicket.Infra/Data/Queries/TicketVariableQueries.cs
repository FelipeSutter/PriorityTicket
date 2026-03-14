using System.Text;

namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com ticket variables
/// </summary>
public static class TicketVariableQueries
{
    public static string CreateTicketVariable(Guid ticketId, Guid variableId, int value, decimal weightApplied)
    {
        var sb = new StringBuilder();

        sb.Append("INSERT INTO priority_ticket.tb_ticket_variables (ticket_id, variable_id, value, weight_applied, created_at) VALUES");
        sb.Append($"('{ticketId}', '{variableId}', '{value}', '{weightApplied}', '{DateTime.Now}')");
        sb.Append("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string GetByTicketId()
    {
        return $@"
            SELECT 
                tv.id, tv.ticket_id, tv.variable_id, v.name as variable_name, tv.value, tv.weight_applied, tv.created_at
            FROM priority_ticket.tb_ticket_variables tv
            INNER JOIN priority_ticket.tb_variables v ON tv.variable_id = v.id
            WHERE tv.ticket_id = @TicketId
            ORDER BY tv.created_at;";
    }

    public static string DeleteByTicketId()
    {
        return $@"
            DELETE FROM priority_ticket.tb_ticket_variables
            WHERE ticket_id = @TicketId;";
    }
}
