using PriorityTicket.Domain.Enums;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// Comparação entre o modelo ponderado (todas as variáveis) e a matriz tradicional Impacto × Urgência
/// </summary>
public class ModelComparisonResponse
{
    public int? Days { get; set; }

    /// <summary>
    /// false quando as variáveis "Impacto" e "Urgência" não foram encontradas (ex.: renomeadas)
    /// </summary>
    public bool Available { get; set; }
    public string? Message { get; set; }

    public string? ImpactVariableName { get; set; }
    public string? UrgencyVariableName { get; set; }

    /// <summary>
    /// Chamados priorizados do período que têm nota de Impacto e de Urgência
    /// </summary>
    public int ComparedTickets { get; set; }

    /// <summary>
    /// Chamados em que os dois modelos deram o mesmo nível
    /// </summary>
    public int AgreementCount { get; set; }

    /// <summary>
    /// Percentual de concordância (0–100, uma casa decimal)
    /// </summary>
    public double AgreementPercent { get; set; }

    /// <summary>
    /// O modelo ponderado deu nível acima do da matriz
    /// </summary>
    public int WeightedHigher { get; set; }

    /// <summary>
    /// O modelo ponderado deu nível abaixo do da matriz
    /// </summary>
    public int WeightedLower { get; set; }

    /// <summary>
    /// Matriz de concordância 4×4: Matrix[nível ponderado][nível da matriz], com os níveis 0 (Baixa) a 3 (Crítica)
    /// </summary>
    public List<List<int>> Matrix { get; set; } = new();

    /// <summary>
    /// Chamados em que os modelos divergem (maior diferença de nível primeiro)
    /// </summary>
    public List<ModelDivergenceResponse> Divergences { get; set; } = new();
}

public class ModelDivergenceResponse
{
    public Guid TicketId { get; set; }
    public string TicketName { get; set; } = string.Empty;
    public PriorityLevelEnum WeightedLevel { get; set; }
    public decimal WeightedScore { get; set; }
    public PriorityLevelEnum MatrixLevel { get; set; }
    public int Impact { get; set; }
    public int Urgency { get; set; }

    /// <summary>
    /// Explicação da diferença (quais outras variáveis puxaram o score para cima ou para baixo)
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Linha da consulta de comparação: uma nota de variável de um chamado priorizado
/// </summary>
public class TicketVariableScoreRow
{
    public Guid TicketId { get; set; }
    public string TicketName { get; set; } = string.Empty;
    public int PriorityLevel { get; set; }
    public decimal PriorityScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public string VariableName { get; set; } = string.Empty;
    public int Value { get; set; }
}
