using StackExchange.Redis;

namespace PriorityTicket.Infra.Cache;

/// <summary>
/// Converte a connection string do Redis para as opções do StackExchange.Redis.
/// Aceita o formato nativo ("host:6379,password=...") e o formato de URL usado pelo Render Key Value
/// ("redis://usuario:senha@host:6379" ou "rediss://..." com TLS).
/// </summary>
public static class RedisConnectionString
{
    public static ConfigurationOptions ToOptions(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string do Redis vazia.", nameof(connectionString));

        var value = connectionString.Trim();
        ConfigurationOptions options;

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == "redis" || uri.Scheme == "rediss"))
        {
            options = new ConfigurationOptions();
            options.EndPoints.Add(uri.Host, uri.Port > 0 ? uri.Port : 6379);
            options.Ssl = uri.Scheme == "rediss";

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var parts = uri.UserInfo.Split(':', 2);
                var user = Uri.UnescapeDataString(parts[0]);
                var password = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : null;

                if (password is null)
                {
                    // redis://senha@host
                    options.Password = user;
                }
                else
                {
                    if (!string.IsNullOrEmpty(user) && user != "default")
                        options.User = user;
                    options.Password = password;
                }
            }
        }
        else
        {
            options = ConfigurationOptions.Parse(value);
        }

        // Nunca derruba a API: conecta em segundo plano e falha rápido se o Redis estiver fora
        options.AbortOnConnectFail = false;
        options.ConnectTimeout = 3000;
        options.SyncTimeout = 2000;
        options.AsyncTimeout = 2000;
        return options;
    }
}
