using PriorityTicket.Domain.DTOs;
using System.Globalization;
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
        sb.Append($"('{ticketId}', '{variableId}', '{value}', '{weightApplied.ToString(CultureInfo.InvariantCulture)}', '{DateTime.Now}')");
        sb.Append("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string CreateTicketVariablesBatch(IEnumerable<CreateTicketVariableDto> ticketVariables)
    {
        var sb = new StringBuilder();
        var variables = ticketVariables.ToList();

        if (!variables.Any())
            throw new ArgumentException("Lista de variáveis não pode estar vazia.", nameof(ticketVariables));

        sb.Append("INSERT INTO priority_ticket.tb_ticket_variables (ticket_id, variable_id, value, weight_applied, created_at)\nVALUES\n");

        for (int i = 0; i < variables.Count; i++)
        {
            var tv = variables[i];
            sb.Append($"('{tv.TicketId}', '{tv.VariableId}', '{tv.Value}', '{tv.Weight.ToString(CultureInfo.InvariantCulture)}', '{DateTime.Now}')");

            if (i < variables.Count - 1)
                sb.Append(",\n");
        }

        sb.Append("\nRETURNING *;");

        return sb.ToString();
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
