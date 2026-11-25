using Npgsql;

namespace PriorityTicket.Infra.Data.Settings;

/// <summary>
/// Normaliza a connection string do PostgreSQL. Aceita tanto o formato do Npgsql
/// ("Host=...;Database=...") quanto a URL usada pelos provedores de nuvem
/// ("postgresql://usuario:senha@host:5432/banco?sslmode=require"), como Render e Neon.
/// </summary>
public static class PostgresConnectionString
{
    /// <param name="raw">Connection string em qualquer um dos dois formatos</param>
    /// <param name="defaultTimeZone">
    /// Fuso aplicado à sessão quando a connection string não define "Timezone".
    /// Garante que NOW() grave a hora local mesmo com o servidor em UTC (padrão na nuvem).
    /// </param>
    public static string Build(string raw, string? defaultTimeZone)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException(
                "Connection string do PostgreSQL não configurada. Defina Postgres:ConnectionString (variável de ambiente Postgres__ConnectionString).");

        var builder = IsUrl(raw) ? FromUrl(raw.Trim()) : new NpgsqlConnectionStringBuilder(raw);

        if (string.IsNullOrWhiteSpace(builder.Timezone) && !string.IsNullOrWhiteSpace(defaultTimeZone))
            builder.Timezone = defaultTimeZone;

        return builder.ConnectionString;
    }

    private static bool IsUrl(string value)
        => value.TrimStart().StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
           || value.TrimStart().StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    private static NpgsqlConnectionStringBuilder FromUrl(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null
        };

        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(parts[0]).ToLowerInvariant();
            var value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;

            switch (key)
            {
                case "sslmode":
                    builder.SslMode = value.ToLowerInvariant() switch
                    {
                        "disable" => SslMode.Disable,
                        "allow" => SslMode.Allow,
                        "prefer" => SslMode.Prefer,
                        "require" => SslMode.Require,
                        "verify-ca" => SslMode.VerifyCA,
                        "verify-full" => SslMode.VerifyFull,
                        _ => builder.SslMode
                    };
                    break;
                case "channel_binding":
                    builder.ChannelBinding = value.ToLowerInvariant() switch
                    {
                        "disable" => ChannelBinding.Disable,
                        "require" => ChannelBinding.Require,
                        _ => ChannelBinding.Prefer
                    };
                    break;
                case "options":
                    builder.Options = value;
                    break;
                // Demais parâmetros de URL não têm equivalente direto e são ignorados
            }
        }

        return builder;
    }
}
