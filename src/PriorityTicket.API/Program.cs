using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using PriorityTicket.API.Filters;
using PriorityTicket.IoC.Configuration;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Controllers + tratamento global de exceções
builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>());
builder.Services.AddEndpointsApiExplorer();

// Swagger com autenticação JWT
builder.Services.ConfigureSwagger();

// PostgreSQL + Dapper
builder.Services.ConfigurePostgres();
builder.Services.ConfigureDapperSnakeCase();

// Cache distribuído: Redis (Redis__ConnectionString) ou memória local
builder.Services.ConfigureCache(builder.Configuration);

// Injeção de dependências
builder.Services.StartDependencyInjection();

// Health check simples (não consulta o banco, para não manter um banco serverless acordado)
builder.Services.AddHealthChecks();

// Atrás de proxy reverso (Render, Docker + Nginx etc.): respeita X-Forwarded-For / X-Forwarded-Proto
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// CORS: somente as origens configuradas em Cors:AllowedOrigins
// (aceita curinga de subdomínio, ex.: "https://*.vercel.app", para os deploys de preview)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .SetIsOriginAllowedToAllowWildcardSubdomains()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Autenticação JWT. Em produção, informe os valores por variáveis de ambiente
// (Jwt__SecretKey, Postgres__ConnectionString) em vez de deixá-los no appsettings.json.
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"];
if (string.IsNullOrWhiteSpace(secretKey) || Encoding.UTF8.GetByteCount(secretKey) < 32)
    throw new InvalidOperationException(
        "Jwt:SecretKey não configurada ou com menos de 32 caracteres. Defina a variável de ambiente Jwt__SecretKey.");

var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer não configurado.");
var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("Jwt:Audience não configurado.");

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.Logger.LogInformation("Cache de chamados: {Provider}",
    !app.Configuration.GetValue("Cache:Enabled", true) ? "desligado"
    : string.IsNullOrWhiteSpace(app.Configuration["Redis:ConnectionString"]) ? "memória local" : "Redis");

// Cria o schema / carrega dados de exemplo se configurado (Database:InitializeOnStartup / SeedOnStartup)
await app.InitializeDatabaseAsync();

app.UseForwardedHeaders();

app.UseSwaggerConfiguration();

// Em contêiner o HTTPS é terminado no proxy (Render, Nginx...): a API escuta só HTTP
if (!app.Configuration.GetValue("DOTNET_RUNNING_IN_CONTAINER", false))
    app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
