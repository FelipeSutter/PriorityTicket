using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;
public class AuthorizationService : IAuthorizationService
{

    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthorizationService(IUserRepository userRepository, IPasswordService passwordService, IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
        _jwtTokenService = jwtTokenService ?? throw new ArgumentNullException(nameof(jwtTokenService));
    }

    /// <summary>
    /// Realiza login do usuário
    /// </summary>
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Email é obrigatório.", nameof(request.Email));
        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("Senha é obrigatória.", nameof(request.Password));

        // Busca o usuário por email
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null)
            throw new UnauthorizedAccessException("Email ou senha inválidos.");

        // Valida a senha
        var passwordValid = _passwordService.VerifyPassword(request.Password, user.PasswordHash);
        if (!passwordValid)
            throw new UnauthorizedAccessException("Email ou senha inválidos.");

        // Gera o token JWT
        var token = _jwtTokenService.GenerateToken(user);

        return new LoginResponse
        {
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Token = token,
            Role = user.Role.ToString(),
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
    }
}
