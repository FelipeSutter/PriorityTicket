namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com variáveis de tickets (todas parametrizadas)
/// </summary>
public static class TicketVariableQueries
{
    /// <summary>
    /// A variável nunca é apagada fisicamente (exclusão lógica), por isso o INNER JOIN
    /// continua trazendo variáveis excluídas depois da criação do chamado.
    /// </summary>
    private const string Select = @"
        SELECT
            tv.id, tv.ticket_id, tv.variable_id, v.name AS variable_name, tv.value, tv.weight_applied,
            (v.deleted_at IS NOT NULL) AS variable_deleted, tv.created_at
        FROM priority_ticket.tb_ticket_variables tv
        INNER JOIN priority_ticket.tb_variables v ON tv.variable_id = v.id";

    public const string Create = @"
        INSERT INTO priority_ticket.tb_ticket_variables (ticket_id, variable_id, value, weight_applied)
        VALUES (@TicketId, @VariableId, @Value, @Weight);";

    public const string GetByTicketId = Select + @"
        WHERE tv.ticket_id = @TicketId
        ORDER BY tv.weight_applied DESC, v.name;";

    public const string GetByTicketIds = Select + @"
        WHERE tv.ticket_id = ANY(@TicketIds)
        ORDER BY tv.weight_applied DESC, v.name;";

    public const string UpdateWeightApplied = @"
        UPDATE priority_ticket.tb_ticket_variables
        SET weight_applied = @Weight
        WHERE id = @Id;";

    public const string DeleteByTicketId = @"
        DELETE FROM priority_ticket.tb_ticket_variables
        WHERE ticket_id = @TicketId;";
}
