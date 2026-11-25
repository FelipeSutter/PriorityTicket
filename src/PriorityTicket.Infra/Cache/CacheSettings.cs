namespace PriorityTicket.Infra.Cache;

/// <summary>
/// Configuração do cache de chamados (seção "Cache" do appsettings / variáveis Cache__*)
/// </summary>
public class CacheSettings
{
    public const string SectionName = "Cache";

    /// <summary>
    /// Liga/desliga o cache (desligado = toda consulta vai ao banco)
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Tempo máximo de vida de cada item, em segundos. A invalidação acontece a cada gravação;
    /// o TTL é a garantia extra caso uma invalidação se perca (ex.: Redis indisponível naquele momento).
    /// </summary>
    public int TtlSeconds { get; set; } = 60;

    /// <summary>
    /// Depois de uma falha do Redis, por quantos segundos o cache é ignorado antes de tentar de novo
    /// </summary>
    public int RetryAfterSeconds { get; set; } = 30;
}
