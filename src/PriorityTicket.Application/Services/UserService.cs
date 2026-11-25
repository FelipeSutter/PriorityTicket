using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Exceptions;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar usuários
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly ITicketCacheService _ticketCache;

    public UserService(IUserRepository userRepository, IPasswordService passwordService, ITicketCacheService ticketCache)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
        _ticketCache = ticketCache ?? throw new ArgumentNullException(nameof(ticketCache));
    }

    /// <summary>
    /// Registra um novo usuário. O cadastro público só cria Usuário ou Analista;
    /// somente um administrador autenticado pode criar outro administrador.
    /// </summary>
    public async Task<UserResponse> RegisterAsync(CreateUserRequest request, CurrentUser? currentUser)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Role == RoleEnum.Admin && currentUser?.IsAdmin != true)
            throw new ForbiddenAccessException("Somente administradores podem cadastrar outros administradores.");

        request.Name = request.Name.Trim();
        request.Email = request.Email.Trim();

        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");

        request.PasswordHash = _passwordService.HashPassword(request.PasswordHash);

        return await _userRepository.CreateAsync(request);
    }

    public async Task<UserResponse> GetByIdAsync(Guid id)
        => await _userRepository.GetByIdAsync(id)
           ?? throw new KeyNotFoundException($"Usuário com ID '{id}' não encontrado.");

    public Task<IEnumerable<UserResponse>> GetAllAsync() => _userRepository.GetAllAsync();

    /// <summary>
    /// Atualiza nome/e-mail (o próprio usuário ou um admin) e role (somente admin).
    /// Quando a role não é enviada, a role atual é mantida.
    /// </summary>
    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request, CurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (currentUser.Id != id && !currentUser.IsAdmin)
            throw new ForbiddenAccessException("Você só pode alterar os seus próprios dados.");

        var user = await GetByIdAsync(id);

        var newRole = request.Role ?? user.Role;
        if (newRole != user.Role)
        {
            if (!currentUser.IsAdmin)
                throw new ForbiddenAccessException("Somente administradores podem alterar a função de um usuário.");
            if (currentUser.Id == id)
                throw new InvalidOperationException("Você não pode alterar a sua própria função.");
        }

        request.Name = request.Name.Trim();
        request.Email = request.Email.Trim();

        if (!string.Equals(user.Email, request.Email, StringComparison.OrdinalIgnoreCase)
            && await _userRepository.EmailExistsAsync(request.Email))
            throw new InvalidOperationException($"Email '{request.Email}' já está em uso.");

        request.Id = id;
        request.Role = newRole;
        await _userRepository.UpdateAsync(request);

        // Nome e e-mail aparecem nos chamados (criador/analista) e no histórico
        await _ticketCache.InvalidateAsync();

        return await GetByIdAsync(id);
    }

    /// <summary>
    /// Exclui um usuário (somente admin; não é possível excluir a si mesmo).
    /// Os chamados que ele assumiu ficam sem analista responsável.
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id, CurrentUser currentUser)
    {
        if (currentUser.Id == id)
            throw new InvalidOperationException("Você não pode excluir o seu próprio usuário.");

        await GetByIdAsync(id);
        var deleted = await _userRepository.DeleteAsync(id);

        // Remove os chamados que ele criou e tira-o dos que assumiu e do histórico
        await _ticketCache.InvalidateAsync();
        return deleted;
    }

    /// <summary>
    /// Altera a senha do usuário autenticado
    /// </summary>
    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userLogin = await _userRepository.GetLoginByIdAsync(userId)
            ?? throw new KeyNotFoundException($"Usuário com ID '{userId}' não encontrado.");

        if (!_passwordService.VerifyPassword(request.CurrentPassword, userLogin.PasswordHash))
            throw new ArgumentException("Senha atual inválida.");

        await _userRepository.ChangePasswordAsync(userId, _passwordService.HashPassword(request.NewPassword));
    }
}
