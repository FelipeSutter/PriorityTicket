using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;

namespace PriorityTicket.IoC.Configuration;

/// <summary>
/// Configuração do Swagger com suporte a autenticação JWT Bearer
/// </summary>
public static class SwaggerConfiguration
{
    /// <summary>
    /// Configura o Swagger com suporte a autenticação JWT
    /// </summary>
    public static void ConfigureSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            // Informações gerais da API
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Priority Ticket API",
                Version = "v1",
                Description = "API para sistema de priorização de chamados de TI baseado em soma ponderada",
                Contact = new OpenApiContact
                {
                    Name = "Priority Ticket",
                    Email = "support@priorityticket.com"
                }
            });

            // Definir o esquema de segurança JWT
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Insira o token JWT começando com 'Bearer ' (ex: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...)"
            });

            // Aplicar o esquema de segurança globalmente
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new string[] { }
                }
            });

            // Incluir comentários XML (se existir arquivo)
            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                c.IncludeXmlComments(xmlPath);
            }
        });
    }

    /// <summary>
    /// Configura a interface do Swagger UI (/swagger).
    /// Ativo quando Swagger:Enabled = true (padrão em Development).
    /// </summary>
    public static void UseSwaggerConfiguration(this WebApplication app)
    {
        var enabled = app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment());
        if (enabled)
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Priority Ticket API v1");
                c.RoutePrefix = "swagger";
            });
        }
    }
}
