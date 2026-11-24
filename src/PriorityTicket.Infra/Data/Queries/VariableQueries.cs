namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com variáveis (todas parametrizadas).
/// Variáveis excluídas (deleted_at preenchido) não aparecem em nenhuma consulta daqui.
/// </summary>
public static class VariableQueries
{
    private const string Columns = "id, name, description, weight, created_at, updated_at";

    public const string Create = $@"
        INSERT INTO priority_ticket.tb_variables (name, description, weight)
        VALUES (@Name, @Description, @Weight)
        RETURNING {Columns};";

    public const string Update = @"
        UPDATE priority_ticket.tb_variables
        SET name = @Name, description = @Description, weight = @Weight, updated_at = NOW()
        WHERE id = @Id AND deleted_at IS NULL;";

    public const string GetById = $@"
        SELECT {Columns}
        FROM priority_ticket.tb_variables
        WHERE id = @Id AND deleted_at IS NULL;";

    public const string GetAll = $@"
        SELECT {Columns}
        FROM priority_ticket.tb_variables
        WHERE deleted_at IS NULL
        ORDER BY weight DESC, name;";

    public const string GetByIdList = $@"
        SELECT {Columns}
        FROM priority_ticket.tb_variables
        WHERE id = ANY(@Ids) AND deleted_at IS NULL;";

    public const string SoftDelete = @"
        UPDATE priority_ticket.tb_variables
        SET deleted_at = NOW(), updated_at = NOW()
        WHERE id = @Id AND deleted_at IS NULL;";

    public const string NameExists = @"
        SELECT COUNT(1)
        FROM priority_ticket.tb_variables
        WHERE LOWER(name) = LOWER(@Name) AND deleted_at IS NULL";

    public const string ActiveWeightSum = @"
        SELECT COALESCE(SUM(weight), 0)
        FROM priority_ticket.tb_variables
        WHERE deleted_at IS NULL";
}
