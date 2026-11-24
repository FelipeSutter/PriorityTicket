namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com tickets (todas parametrizadas)
/// </summary>
public static class TicketQueries
{
    /// <summary>
    /// SELECT com os dados do criador e do analista responsável
    /// </summary>
    private const string SelectWithUsers = @"
        SELECT
            t.id, t.user_id, u.name AS user_name, u.email AS user_email,
            t.name, t.description, t.status, t.priority_level, t.priority_score,
            t.created_at, t.updated_at,
            t.user_updated_id, uu.name AS user_updated_name, uu.email AS user_updated_email
        FROM priority_ticket.tb_ticket t
        INNER JOIN priority_ticket.tb_user u ON u.id = t.user_id
        LEFT JOIN priority_ticket.tb_user uu ON uu.id = t.user_updated_id";

    /// <summary>
    /// Ranking: chamados ativos antes dos finalizados (Resolvido, Fechado, Cancelado),
    /// depois nível de prioridade, score e, em caso de empate, o mais antigo primeiro.
    /// Chamados ainda não priorizados (nível -1) ficam no fim do grupo ativo.
    /// </summary>
    private const string RankingOrder = @"
        ORDER BY
            CASE WHEN t.status IN (3, 4, 5) THEN 1 ELSE 0 END,
            t.priority_level DESC,
            t.priority_score DESC,
            t.created_at ASC";

    public const string Create = @"
        INSERT INTO priority_ticket.tb_ticket (user_id, name, description, status, priority_level, priority_score)
        VALUES (@UserId, @Name, @Description, @Status, @PriorityLevel, 0)
        RETURNING id;";

    public const string Update = @"
        UPDATE priority_ticket.tb_ticket
        SET name = @Name, description = @Description, status = @Status,
            user_updated_id = @UserUpdatedId, updated_at = NOW()
        WHERE id = @Id;";

    public const string UpdatePriority = @"
        UPDATE priority_ticket.tb_ticket
        SET priority_level = @PriorityLevel, priority_score = @PriorityScore, status = @Status, updated_at = NOW()
        WHERE id = @Id;";

    public const string GetById = SelectWithUsers + @"
        WHERE t.id = @Id;";

    public const string DeleteById = @"
        DELETE FROM priority_ticket.tb_ticket
        WHERE id = @Id;";

    /// <summary>
    /// Monta a consulta paginada e a de contagem com os filtros informados.
    /// Os valores sempre vão como parâmetros (@UserId, @Status, @PriorityLevel, @Search).
    /// </summary>
    public static (string Page, string Count) BuildPaged(bool byUser, bool byStatus, bool byPriority, bool bySearch)
    {
        var conditions = new List<string>();
        if (byUser) conditions.Add("t.user_id = @UserId");
        if (byStatus) conditions.Add("t.status = @Status");
        if (byPriority) conditions.Add("t.priority_level = @PriorityLevel");
        if (bySearch) conditions.Add("(t.name ILIKE @Search OR t.description ILIKE @Search)");

        var where = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;

        var page = SelectWithUsers + where + RankingOrder + " LIMIT @PageSize OFFSET @Offset;";
        var count = "SELECT COUNT(*) FROM priority_ticket.tb_ticket t" + where + ";";
        return (page, count);
    }
}
