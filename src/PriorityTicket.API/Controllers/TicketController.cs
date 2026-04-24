namespace PriorityTicket.API.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Controller para gerenciar tickets (chamados)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly ITokenContextService _tokenContextService;
    private readonly TicketValidator _ticketValidator;
    private readonly UpdateTicketValidator _updateTicketValidator;

    public TicketController(ITicketService ticketService, ITokenContextService tokenContextService)
    {
        _ticketService = ticketService ?? throw new ArgumentNullException(nameof(ticketService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
        _ticketValidator = new TicketValidator();
        _updateTicketValidator = new UpdateTicketValidator();
    }

    /// <summary>
    /// Cria um novo ticket com variáveis associadas
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _ticketValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                message = "Validação falhou.",
                errors = validationResult.Errors.GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToList())
            });
        }

        try
        {
            // Obtém o ID do usuário do token
            var userId = _tokenContextService.GetUserId();
            request.UserId = userId;

            var result = await _ticketService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        } 
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        } 
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        } 
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        } 
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém um ticket por ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<TicketResponse>> GetById(Guid id)
    {
        try
        {
            var result = await _ticketService.GetByIdAsync(id);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém todos os tickets com paginação
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<TicketResponse>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var result = await _ticketService.GetAllAsync(page, pageSize);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém tickets do usuário autenticado com paginação
    /// </summary>
    [HttpGet("user")]
    public async Task<ActionResult<PaginatedResponse<TicketResponse>>> GetByUser([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            // Obtém o ID do usuário do token
            var userId = _tokenContextService.GetUserId();
            var result = await _ticketService.GetByUserIdAsync(userId, page, pageSize);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Atualiza um ticket
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<TicketResponse>> Update(Guid id, [FromBody] UpdateTicketRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _updateTicketValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                message = "Validação falhou.",
                errors = validationResult.Errors.GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToList())
            });
        }

        try
        {
            var userId = _tokenContextService.GetUserId();
            request.UserId = userId;

            var result = await _ticketService.UpdateAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Reprioriza um ticket baseado nas variáveis atuais
    /// </summary>
    [HttpPost("{id}/reprioritize")]
    public async Task<ActionResult<TicketResponse>> Reprioritize(Guid id)
    {
        try
        {
            var result = await _ticketService.ReprioritizeAsync(id);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Deleta um ticket
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _ticketService.DeleteAsync(id);
            if (!result)
                return NotFound(new { message = "Ticket não encontrado." });

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }
}
