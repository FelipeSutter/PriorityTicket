namespace PriorityTicket.Application.Services;

using PriorityTicket.Application.DTOs;
using PriorityTicket.Domain.Entities;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Infra.Repositories;
using PriorityTicket.Infra.Security;

/// <summary>
/// Serviço de aplicação para gerenciar usuários
/// </summary>
public class UserApplicationService
{
    private readonly IUserRepository _userRepository;
    private readonly JwtTokenService _jwtTokenService;

    public UserApplicationService(IUserRepository userRepository, JwtTokenService jwtTokenService)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _jwtTokenService = jwtTokenService ?? throw new ArgumentNullException(nameof(jwtTokenService));
    }

    /// <summary>
    /// Registra um novo usuário
    /// </summary>
    public async Task<UserResponse> RegisterAsync(CreateUserRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Nome é obrigatório.", nameof(request.Name));
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Email é obrigatório.", nameof(request.Email));
        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("Senha é obrigatória.", nameof(request.Password));

        // Verifica se o email já existe
        var emailExists = await _userRepository.EmailExistsAsync(request.Email);
        if (emailExists)
            throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");

        // Faz hash da senha
        var passwordHash = PasswordService.HashPassword(request.Password);

        // Cria a entidade usuário
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Email = request.Email,
            PasswordHash = passwordHash,
            Role = (RoleEnum)request.Role,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Salva no repositório
        var createdUser = await _userRepository.CreateAsync(user);

        return MapToResponse(createdUser);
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
        var passwordValid = PasswordService.VerifyPassword(request.Password, user.PasswordHash);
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

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    public async Task<UserResponse> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        return MapToResponse(user);
    }

    /// <summary>
    /// Obtém todos os usuários
    /// </summary>
    public async Task<IEnumerable<UserResponse>> GetAllAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(MapToResponse);
    }

    /// <summary>
    /// Atualiza um usuário
    /// </summary>
    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        // Obtém o usuário existente
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        // Verifica se o novo email já existe em outro usuário
        if (user.Email != request.Email)
        {
            var emailExists = await _userRepository.EmailExistsAsync(request.Email);
            if (emailExists)
                throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");
        }

        // Atualiza as propriedades
        user.Name = request.Name;
        user.Email = request.Email;
        user.Role = (RoleEnum)request.Role;
        user.UpdatedAt = DateTime.UtcNow;

        // Salva as alterações
        var updatedUser = await _userRepository.UpdateAsync(user);

        return MapToResponse(updatedUser);
    }

    /// <summary>
    /// Deleta um usuário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

        return await _userRepository.DeleteAsync(id);
    }

    /// <summary>
    /// Mapeia uma entidade User para UserResponse
    /// </summary>
    private static UserResponse MapToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
