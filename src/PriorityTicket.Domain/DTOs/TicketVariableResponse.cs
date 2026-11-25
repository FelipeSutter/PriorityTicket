namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para resposta de ticket variable
/// </summary>
public class TicketVariableResponse
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid VariableId { get; set; }
    public string VariableName { get; set; } = string.Empty;
    public int Value { get; set; }

    /// <summary>
    /// Peso usado no último cálculo do score (criação, priorização ou repriorização).
    /// Σ(Value × WeightApplied) é sempre igual ao PriorityScore do chamado.
    /// </summary>
    public decimal WeightApplied { get; set; }

    /// <summary>
    /// Indica se a variável foi excluída depois que o chamado foi criado
    /// </summary>
    public bool VariableDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}
