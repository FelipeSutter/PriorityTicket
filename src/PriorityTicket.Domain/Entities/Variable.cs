namespace PriorityTicket.Domain.Entities;

/// <summary>
/// Entidade que representa a tabela tb_variables
/// </summary>
public class Variable
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Exclusão lógica: a variável continua vinculada aos chamados antigos
    /// </summary>
    public DateTime? DeletedAt { get; set; }
}
