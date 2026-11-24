namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com comentários (todas parametrizadas)
/// </summary>
public static class CommentQueries
{
    private const string Select = @"
        SELECT c.id, c.ticket_id, c.user_id, u.name AS user_name, c.content, c.created_at, c.updated_at
        FROM priority_ticket.tb_comments c
        INNER JOIN priority_ticket.tb_user u ON c.user_id = u.id";

    public const string Create = @"
        INSERT INTO priority_ticket.tb_comments (ticket_id, user_id, content)
        VALUES (@TicketId, @UserId, @Content)
        RETURNING id;";

    public const string Update = @"
        UPDATE priority_ticket.tb_comments
        SET content = @Content, updated_at = NOW()
        WHERE id = @Id;";

    public const string GetById = Select + @"
        WHERE c.id = @Id;";

    public const string GetAll = Select + @"
        ORDER BY c.created_at DESC;";

    public const string GetByTicketId = Select + @"
        WHERE c.ticket_id = @TicketId
        ORDER BY c.created_at ASC;";

    public const string DeleteById = @"
        DELETE FROM priority_ticket.tb_comments
        WHERE id = @Id;";
}
