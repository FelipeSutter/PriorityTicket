using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.Domain.DTOs;
using IAuthorizationService = PriorityTicket.Domain.Interfaces.Services.IAuthorizationService;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Autenticação
/// </summary>
public class AuthorizationController : ApiControllerBase
{
    private readonly IAuthorizationService _authorizationService;

    public AuthorizationController(IAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <summary>
    /// Realiza login do usuário e retorna o token JWT
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
        => Ok(await _authorizationService.LoginAsync(request));
}
