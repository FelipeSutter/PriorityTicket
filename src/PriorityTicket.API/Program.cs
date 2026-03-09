var builder = WebApplication.CreateBuilder(args);

// Adicionar configurações JWT
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey não configurada.");
var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer não configurado.");
var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience não configurado.");

// Adicionar serviços
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Registrar dependências de Infra
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string não configurada.");

builder.Services.AddSingleton(new PriorityTicket.Infra.Data.DatabaseConnection(connectionString));
builder.Services.AddScoped<PriorityTicket.Infra.Repositories.IUserRepository, PriorityTicket.Infra.Repositories.UserRepository>();
builder.Services.AddSingleton(new PriorityTicket.Infra.Security.JwtTokenService(secretKey, issuer, audience));

// Registrar Application Services
builder.Services.AddScoped<PriorityTicket.Application.Services.UserApplicationService>();

// Configurar autenticação JWT
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = issuer;
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                System.Text.Encoding.UTF8.GetBytes(secretKey)),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
