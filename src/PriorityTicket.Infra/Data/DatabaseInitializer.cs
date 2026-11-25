using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using PriorityTicket.Infra.Data.Settings;

namespace PriorityTicket.Infra.Data;

/// <summary>
/// Cria/atualiza o schema e, opcionalmente, carrega os dados de exemplo na inicialização da API.
/// Útil em hospedagens sem acesso a shell (ex.: plano gratuito do Render).
/// Os scripts são idempotentes, então rodar a cada inicialização é seguro.
///
/// Configuração:
///   Database:InitializeOnStartup = true  → executa sql/create-tables-priority-ticket.sql
///   Database:SeedOnStartup       = true  → executa também sql/seed-chamados-exemplo.sql
///   Database:ScriptsPath         = pasta dos scripts (padrão: "sql" ao lado da DLL)
/// </summary>
public sealed class DatabaseInitializer
{
    private const string CreateScript = "create-tables-priority-ticket.sql";
    private const string SeedScript = "seed-chamados-exemplo.sql";
    private const long AdvisoryLockKey = 7_200_240_001; // evita duas instâncias inicializando ao mesmo tempo

    private readonly IPostgresSettings _settings;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IPostgresSettings settings, IConfiguration configuration, ILogger<DatabaseInitializer> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var initialize = _configuration.GetValue("Database:InitializeOnStartup", false);
        var seed = _configuration.GetValue("Database:SeedOnStartup", false);

        if (!initialize && !seed)
            return;

        var scriptsPath = _configuration["Database:ScriptsPath"];
        if (string.IsNullOrWhiteSpace(scriptsPath))
            scriptsPath = Path.Combine(AppContext.BaseDirectory, "sql");

        await using var connection = new NpgsqlConnection(_settings.ConnectionString);
        await OpenWithRetryAsync(connection, cancellationToken);

        await ExecuteAsync(connection, $"SELECT pg_advisory_lock({AdvisoryLockKey});", cancellationToken);
        try
        {
            // O schema é sempre garantido antes da carga de exemplo
            await RunScriptAsync(connection, Path.Combine(scriptsPath, CreateScript), cancellationToken);

            if (seed)
                await RunScriptAsync(connection, Path.Combine(scriptsPath, SeedScript), cancellationToken);
        }
        finally
        {
            await ExecuteAsync(connection, $"SELECT pg_advisory_unlock({AdvisoryLockKey});", CancellationToken.None);
        }
    }

    private async Task RunScriptAsync(NpgsqlConnection connection, string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Script SQL não encontrado: {path}", path);

        _logger.LogInformation("Executando script do banco: {Script}", Path.GetFileName(path));

        // Avisos do PostgreSQL (RAISE NOTICE) vão para o log da API
        connection.Notice += OnNotice;
        try
        {
            await ExecuteAsync(connection, await File.ReadAllTextAsync(path, cancellationToken), cancellationToken);
        }
        finally
        {
            connection.Notice -= OnNotice;
        }
    }

    private void OnNotice(object? sender, NpgsqlNoticeEventArgs e)
    {
        // Só as mensagens dos próprios scripts (RAISE NOTICE = SQLSTATE 00000);
        // ignora avisos como "relação já existe, ignorando" das reexecuções idempotentes
        if (e.Notice.SqlState == "00000")
            _logger.LogInformation("PostgreSQL: {Message}", e.Notice.MessageText);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 300 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Bancos gratuitos na nuvem (ex.: Neon) podem levar alguns segundos para "acordar"
    /// </summary>
    private async Task OpenWithRetryAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        const int maxAttempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await connection.OpenAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && ex is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
            {
                _logger.LogWarning("Banco indisponível (tentativa {Attempt}/{Max}): {Message}. Nova tentativa em 3 s.", attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
            }
        }
    }
}
