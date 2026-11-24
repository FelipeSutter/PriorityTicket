namespace PriorityTicket.Domain.Bases;

/// <summary>
/// Classe base para DTO de variáveis
/// </summary>
public abstract class VariableBase
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Weight { get; set; }
}
