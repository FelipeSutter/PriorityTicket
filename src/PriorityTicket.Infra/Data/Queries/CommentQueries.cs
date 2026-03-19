using PriorityTicket.Domain.DTOs;
using System.Text;

namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com comentários
/// </summary>
public static class CommentQueries
{
    public static string CreateComment(this CreateCommentRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("INSERT INTO priority_ticket.tb_comments (ticket_id, user_id, content, created_at, updated_at) VALUES");
        sb.AppendLine($"('{request.TicketId}', '{request.UserId}', '{request.Content}', '{DateTime.Now}', '{DateTime.Now}')");
        sb.Append("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string UpdateComment(this UpdateCommentRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("UPDATE priority_ticket.tb_comments");
        sb.AppendLine($"SET content = '{request.Content}', updated_at = '{DateTime.Now}'");
        sb.AppendLine($"WHERE id = '{request.Id}'");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string GetById()
    {
        return $@"
            SELECT 
                c.id, c.ticket_id, c.user_id, u.name as user_name, c.content, c.created_at, c.updated_at
            FROM priority_ticket.tb_comments c
            INNER JOIN priority_ticket.tb_user u ON c.user_id = u.id
            WHERE c.id = @Id;";
    }

    public static string GetAll()
    {
        return $@"
            SELECT 
                c.id, c.ticket_id, c.user_id, u.name as user_name, c.content, c.created_at, c.updated_at
            FROM priority_ticket.tb_comments c
            INNER JOIN priority_ticket.tb_user u ON c.user_id = u.id
            ORDER BY c.created_at DESC;";
    }

    public static string GetByTicketId()
    {
        return $@"
            SELECT 
                c.id, c.ticket_id, c.user_id, u.name as user_name, c.content, c.created_at, c.updated_at
            FROM priority_ticket.tb_comments c
            INNER JOIN priority_ticket.tb_user u ON c.user_id = u.id
            WHERE c.ticket_id = @TicketId
            ORDER BY c.created_at DESC;";
    }

    public static string DeleteById()
    {
        return $@"
            DELETE FROM priority_ticket.tb_comments
            WHERE id = @Id;";
    }
}
