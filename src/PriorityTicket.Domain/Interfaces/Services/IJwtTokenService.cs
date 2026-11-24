using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface IJwtTokenService
{
    /// <summary>
    /// Gera o token JWT e devolve a data de expiração (configurada em Jwt:TokenExpirationMinutes)
    /// </summary>
    (string Token, DateTime ExpiresAt) GenerateToken(UserLoginResponse user);
}
