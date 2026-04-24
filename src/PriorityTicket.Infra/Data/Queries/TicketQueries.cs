using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using System.Text;

namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com tickets
/// </summary>
public static class TicketQueries
{
    public static string CreateTicket(this CreateTicketRequest request)
    {
        var sb = new StringBuilder();

        sb.Append("INSERT INTO priority_ticket.tb_ticket (user_id, name, description, status, priority_level, priority_score, created_at, updated_at) VALUES");
        sb.Append($"('{request.UserId}', '{request.Name}', '{request.Description}', '{(int)StatusEnum.PendingPrioritization}', '{(int)PriorityLevelEnum.NotPrioritized}', '0', '{DateTime.Now}', '{DateTime.Now}')");
        sb.Append("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string UpdateTicket(this UpdateTicketRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("UPDATE priority_ticket.tb_ticket");
        sb.AppendLine($"SET name = '{request.Name}', description = '{request.Description}', status = '{request.Status}', user_updated_id = '{request.UserId}', updated_at = '{DateTime.Now}'");
        sb.AppendLine($"WHERE id = '{request.Id}'");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string GetById()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            WHERE id = @Id;";
    }

    public static string GetAll()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            ORDER BY priority_level DESC, created_at DESC;";
    }

    public static string GetByUserId()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            WHERE user_id = @UserId
            ORDER BY created_at DESC;";
    }

    public static string GetByIdList()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            WHERE id = ANY(@Ids);";
    }

    public static string UpdateStatus()
    {
        return $@"
            UPDATE priority_ticket.tb_ticket
            SET status = @Status, updated_at = @UpdatedAt, user_updated_id = @UserUpdatedId
            WHERE id = @Id;";
    }

    public static string UpdatePriority()
    {
        return $@"
            UPDATE priority_ticket.tb_ticket
            SET priority_level = @PriorityLevel, priority_score = @PriorityScore, status = @Status, updated_at = @UpdatedAt
            WHERE id = @Id;";
    }

    public static string DeleteById()
    {
        return $@"
            DELETE FROM priority_ticket.tb_ticket
            WHERE id = @Id;";
    }

    public static string GetAllPaginated()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            ORDER BY priority_level DESC, created_at DESC
            LIMIT @PageSize OFFSET @Offset;";
    }

    public static string GetAllCount()
    {
        return $@"
            SELECT COUNT(*) as total
            FROM priority_ticket.tb_ticket;";
    }

    public static string GetByUserIdPaginated()
    {
        return $@"
            SELECT 
                id, user_id, name, description, status, priority_level, priority_score, created_at, updated_at, user_updated_id
            FROM priority_ticket.tb_ticket
            WHERE user_id = @UserId
            ORDER BY created_at DESC
            LIMIT @PageSize OFFSET @Offset;";
    }

    public static string GetByUserIdCount()
    {
        return $@"
            SELECT COUNT(*) as total
            FROM priority_ticket.tb_ticket
            WHERE user_id = @UserId;";
    }
}
