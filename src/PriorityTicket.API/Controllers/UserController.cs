using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Controller para gerenciar usuários
/// </summary>
[Authorize]
public class UserController : ApiControllerBase
{
    private readonly IUserService _userService;
    private readonly ITokenContextService _tokenContextService;

    public UserController(IUserService userService, ITokenContextService tokenContextService)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
    }

    /// <summary>
    /// Cadastro público (Usuário ou Analista). Para criar um Admin é preciso estar autenticado como Admin.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<UserResponse>> Register([FromBody] CreateUserRequest request)
    {
        if (await ValidateAsync(new UserValidator(), request) is { } invalid)
            return invalid;

        var result = await _userService.RegisterAsync(request, _tokenContextService.TryGetCurrentUser());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Obtém um usuário por ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
        => Ok(await _userService.GetByIdAsync(id));

    /// <summary>
    /// Obtém todos os usuários (Admin)
    /// </summary>
    [HttpGet("list")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll()
        => Ok(await _userService.GetAllAsync());

    /// <summary>
    /// Atualiza nome/e-mail (o próprio usuário ou Admin) e a role (somente Admin; opcional)
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserResponse>> Update(Guid id, [FromBody] UpdateUserRequest request)
    {
        if (await ValidateAsync(new UpdateUserValidator(), request) is { } invalid)
            return invalid;

        return Ok(await _userService.UpdateAsync(id, request, _tokenContextService.GetCurrentUser()));
    }

    /// <summary>
    /// Exclui um usuário (Admin). Chamados que ele assumiu ficam sem analista responsável.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _userService.DeleteAsync(id, _tokenContextService.GetCurrentUser());
        return NoContent();
    }

    /// <summary>
    /// Altera a senha do usuário autenticado
    /// </summary>
    [HttpPut("change-password")]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (await ValidateAsync(new ChangePasswordValidator(), request) is { } invalid)
            return invalid;

        await _userService.ChangePasswordAsync(_tokenContextService.GetUserId(), request);
        return Ok(new { message = "Senha alterada com sucesso." });
    }
}
