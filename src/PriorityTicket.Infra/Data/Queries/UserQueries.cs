namespace PriorityTicket.Infra.Data.Queries;

/// <summary>
/// Queries para operações com usuários (todas parametrizadas)
/// </summary>
public static class UserQueries
{
    private const string PublicColumns = "id, name, email, role, created_at, updated_at";

    public const string Create = $@"
        INSERT INTO priority_ticket.tb_user (name, email, password_hash, role)
        VALUES (@Name, @Email, @PasswordHash, @Role)
        RETURNING {PublicColumns};";

    public const string Update = @"
        UPDATE priority_ticket.tb_user
        SET name = @Name, email = @Email, role = @Role, updated_at = NOW()
        WHERE id = @Id;";

    public const string GetById = $@"
        SELECT {PublicColumns}
        FROM priority_ticket.tb_user
        WHERE id = @Id;";

    public const string GetLoginById = $@"
        SELECT {PublicColumns}, password_hash
        FROM priority_ticket.tb_user
        WHERE id = @Id;";

    public const string GetByEmail = $@"
        SELECT {PublicColumns}, password_hash
        FROM priority_ticket.tb_user
        WHERE LOWER(email) = LOWER(@Email);";

    public const string GetAll = $@"
        SELECT {PublicColumns}
        FROM priority_ticket.tb_user
        ORDER BY created_at DESC;";

    public const string Delete = @"
        DELETE FROM priority_ticket.tb_user
        WHERE id = @Id;";

    public const string EmailExists = @"
        SELECT COUNT(1)
        FROM priority_ticket.tb_user
        WHERE LOWER(email) = LOWER(@Email);";

    public const string ChangePassword = @"
        UPDATE priority_ticket.tb_user
        SET password_hash = @NewPasswordHash, updated_at = NOW()
        WHERE id = @Id;";
}
