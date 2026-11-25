using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Infra.Cache;

/// <summary>
/// Cache de chamados sobre <see cref="IDistributedCache"/> (Redis quando configurado; memória local caso contrário).
///
/// Invalidação por versão: toda chave inclui a versão atual (guardada no próprio cache) e cada gravação troca
/// essa versão, tornando obsoletas de uma vez todas as listagens (página × filtros × busca × usuário), detalhes
/// e históricos. As chaves antigas expiram sozinhas pelo TTL.
///
/// Degradação controlada: se o Redis falhar, a consulta vai ao banco e o cache fica desligado por
/// <see cref="CacheSettings.RetryAfterSeconds"/>; uma invalidação perdida nesse intervalo é aplicada
/// assim que o Redis voltar.
/// </summary>
public sealed class DistributedTicketCacheService : ITicketCacheService
{
    private const string Prefix = "priorityticket:tickets:";
    private const string VersionKey = Prefix + "version";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly ILogger<DistributedTicketCacheService> _logger;
    private readonly CacheSettings _settings;

    private long _skipUntilTicks;            // cache ignorado até este instante (UTC) após uma falha
    private int _pendingInvalidation;        // 1 = houve gravação enquanto o cache estava indisponível

    public DistributedTicketCacheService(
        IDistributedCache cache,
        IOptions<CacheSettings> settings,
        ILogger<DistributedTicketCacheService> logger)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory) where T : class
    {
        ArgumentNullException.ThrowIfNull(factory);

        if (!await IsAvailableAsync())
            return await factory();

        string fullKey;
        try
        {
            fullKey = $"{Prefix}v{await GetVersionAsync()}:{key}";
            var cached = await _cache.GetStringAsync(fullKey);
            if (cached is not null)
            {
                _logger.LogDebug("Cache HIT {Key}", fullKey);
                return JsonSerializer.Deserialize<T>(cached, JsonOptions);
            }
        }
        catch (Exception ex)
        {
            Disable(ex);
            return await factory();
        }

        _logger.LogDebug("Cache MISS {Key}", fullKey);
        var value = await factory();
        if (value is null)
            return null;

        try
        {
            await _cache.SetStringAsync(fullKey, JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_settings.TtlSeconds) });
        }
        catch (Exception ex)
        {
            Disable(ex);
        }

        return value;
    }

    public async Task InvalidateAsync()
    {
        if (!_settings.Enabled)
            return;

        if (IsDisabledByFailure())
        {
            Interlocked.Exchange(ref _pendingInvalidation, 1);
            return;
        }

        try
        {
            await BumpVersionAsync();
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _pendingInvalidation, 1);
            Disable(ex);
        }
    }

    /// <summary>
    /// Cache ligado e sem falha recente. Ao voltar de uma falha, aplica a invalidação pendente antes de usar o cache.
    /// </summary>
    private async Task<bool> IsAvailableAsync()
    {
        if (!_settings.Enabled || IsDisabledByFailure())
            return false;

        if (Interlocked.Exchange(ref _pendingInvalidation, 0) == 1)
        {
            try
            {
                await BumpVersionAsync();
                _logger.LogInformation("Cache de chamados disponível novamente; versão renovada.");
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref _pendingInvalidation, 1);
                Disable(ex);
                return false;
            }
        }

        return true;
    }

    private async Task<string> GetVersionAsync()
    {
        var version = await _cache.GetStringAsync(VersionKey);
        if (version is not null)
            return version;

        // Primeira utilização (ou Redis reiniciado, já que o Key Value gratuito não persiste dados)
        return await BumpVersionAsync();
    }

    private async Task<string> BumpVersionAsync()
    {
        var version = Guid.NewGuid().ToString("N")[..12];
        await _cache.SetStringAsync(VersionKey, version);
        return version;
    }

    private bool IsDisabledByFailure() => DateTime.UtcNow.Ticks < Interlocked.Read(ref _skipUntilTicks);

    private void Disable(Exception ex)
    {
        var retryAfter = TimeSpan.FromSeconds(Math.Max(1, _settings.RetryAfterSeconds));
        Interlocked.Exchange(ref _skipUntilTicks, DateTime.UtcNow.Add(retryAfter).Ticks);
        _logger.LogWarning(ex, "Cache de chamados indisponível; consultando o banco direto pelos próximos {Seconds} s.",
            retryAfter.TotalSeconds);
    }
}
