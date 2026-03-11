using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;
using IAuthorizationService = PriorityTicket.Domain.Interfaces.Services.IAuthorizationService;

namespace PriorityTicket.API.Controllers;
[Route("api/[controller]")]
[ApiController]
public class AuthorizationController : ControllerBase
{

    private readonly IAuthorizationService _authorizationService;

    public AuthorizationController(IAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <summary>
    /// Realiza login do usuário
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        try
        {
            var result = await _authorizationService.LoginAsync(request);
            return Ok(result);
        } catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        } catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        } catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }
}
