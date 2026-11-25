# =====================================================================
# PriorityTicket API (.NET 8) — imagem de produção
# Build (na raiz do repositório PriorityTicket):
#   docker build -t priorityticket-api .
# A porta vem da variável PORT (o Render define automaticamente; padrão 8080).
# =====================================================================

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source

# Restaura dependências primeiro (cache de camadas)
COPY src/PriorityTicket.sln src/
COPY src/PriorityTicket.API/PriorityTicket.API.csproj src/PriorityTicket.API/
COPY src/PriorityTicket.Application/PriorityTicket.Application.csproj src/PriorityTicket.Application/
COPY src/PriorityTicket.Domain/PriorityTicket.Domain.csproj src/PriorityTicket.Domain/
COPY src/PriorityTicket.Infra/PriorityTicket.Infra.csproj src/PriorityTicket.Infra/
COPY src/PriorityTicket.IoC/PriorityTicket.IoC.csproj src/PriorityTicket.IoC/
RUN dotnet restore src/PriorityTicket.API/PriorityTicket.API.csproj

# Código + scripts SQL (copiados para a pasta "sql" da publicação)
COPY src/ src/
COPY infra/SQL/ infra/SQL/
RUN dotnet publish src/PriorityTicket.API/PriorityTicket.API.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    TZ=America/Sao_Paulo

COPY --from=build /app .

# Usuário sem privilégios (já existe na imagem oficial do .NET 8)
USER app

EXPOSE 8080
CMD ["sh", "-c", "exec dotnet PriorityTicket.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
