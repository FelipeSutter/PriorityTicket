using PriorityTicket.Domain.DTOs;
using System.Globalization;
using System.Text;

namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com variáveis
/// </summary>
public static class VariableQueries
{
    public static string CreateVariable(this CreateVariableRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("INSERT INTO priority_ticket.tb_variables (name, description, weight) VALUES");
        sb.AppendLine($"('{request.Name}', '{request.Description}', {request.Weight.ToString(CultureInfo.InvariantCulture)})");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string UpdateVariable(this UpdateVariableRequest request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("UPDATE priority_ticket.tb_variables");
        sb.AppendLine($"SET name = '{request.Name}', description = '{request.Description}', weight = {request.Weight.ToString(CultureInfo.InvariantCulture)}, updated_at = '{DateTime.Now}'");
        sb.AppendLine($"WHERE id = '{request.Id}'");
        sb.AppendLine("RETURNING *;");

        var query = sb.ToString();

        return query;
    }

    public static string GetById()
    {
        return $@"
            SELECT 
                id, name, description, weight, created_at, updated_at
            FROM priority_ticket.tb_variables
            WHERE id = @Id;";
    }

    public static string GetAll()
    {
        return $@"
            SELECT 
                id, name, description, weight, created_at, updated_at
            FROM priority_ticket.tb_variables
            ORDER BY created_at DESC;";
    }

    public static string GetByIdList()
    {
        return $@"
            SELECT 
                id, name, description, weight, created_at, updated_at
            FROM priority_ticket.tb_variables
            WHERE id = ANY(@Ids);";
    }

    public static string GetByName()
    {
        return $@"
            SELECT 
                id, name, description, weight, created_at, updated_at
            FROM priority_ticket.tb_variables
            WHERE name = @Name;";
    }

    public static string DeleteById()
    {
        return $@"
            DELETE FROM priority_ticket.tb_variables
            WHERE id = @Id;";
    }
}
