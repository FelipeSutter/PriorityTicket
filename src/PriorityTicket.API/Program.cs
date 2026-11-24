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

// Injeção de dependências
builder.Services.StartDependencyInjection();

// CORS: somente as origens configuradas em Cors:AllowedOrigins
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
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

app.UseSwaggerConfiguration();

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
