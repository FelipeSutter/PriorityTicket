using PriorityTicket.Domain.DTOs;
using System.Text;

namespace PriorityTicket.Infra.Data.Queries;
public static class UserQueries
{

    public static string CreateUser(this CreateUserRequest request) 
    {
        var sb = new StringBuilder();

        sb.AppendLine("INSERT INTO priority_ticket.tb_user (name, email, password_hash, role) VALUES");
        sb.AppendLine($"('{request.Name}', '{request.Email}', '{request.PasswordHash}', '{(int)request.Role}')");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string UpdateUser(this UpdateUserRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("UPDATE priority_ticket.tb_user");
        sb.AppendLine($"SET name = '{request.Name}', email = '{request.Email}', role = '{(int)request.Role}', updated_at = '{DateTime.Now}'");
        sb.AppendLine($"WHERE id = '{request.Id}'");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string GetById()
    {
        return $@"
            SELECT 
                id, name, email, role, created_at, updated_at
            FROM priority_ticket.tb_user
            WHERE id = @Id;";
    }

    public static string GetByEmail()
    {
        return $@"
            SELECT 
                id, name, email, password_hash, role, created_at, updated_at
            FROM priority_ticket.tb_user
            WHERE email = @Email;";
    }

    public static string GetAll()
    {
        return $@"
            SELECT 
                id, name, email, password_hash, role, created_at, updated_at
            FROM priority_ticket.tb_user
            ORDER BY created_at DESC;";
    }

    public static string DeleteUser()
    {
        return $@"
            DELETE FROM priority_ticket.tb_user
            WHERE id = @Id;";
    }

    public static string GetEmailExistence()
    {
        return $@"
            SELECT COUNT(1) FROM priority_ticket.tb_user
            WHERE email = @Email;";
    }

    public static string ChangePassword()
    {
        return $@"
            UPDATE priority_ticket.tb_user
            SET password_hash = @NewPasswordHash, updated_at = '{DateTime.Now}'
            WHERE id = @Id
            RETURNING *;";
    }
}
