namespace PriorityTicket.API.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public TicketController(ITicketService ticketService)
    {
        _ticketService = ticketService ?? throw new ArgumentNullException(nameof(ticketService));
    }

    /// <summary>
    /// Cria um novo ticket com variáveis associadas
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
    {
        // TODO: Validar o modelo de entrada usando Data Annotations ou FluentValidation ao invés de fazer a validação manualmente no serviço.
        // Isso simplificaria o código e garantiria que as regras de validação sejam aplicadas consistentemente.
        // Também é necessário adicionar a validação de que o usuário existe antes de tentar criar um ticket para ele, para evitar erros de referência a usuários inexistentes.
        // Para isso é necessário pegar através do token enviado na requisição o ID do usuário e nome e validar se ele existe no banco de dados antes de criar o ticket.
        try
        {
            var result = await _ticketService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        } catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        } catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        } catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        } catch (Exception ex)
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
    /// Obtém todos os tickets
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TicketResponse>>> GetAll()
    {
        try
        {
            var result = await _ticketService.GetAllAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém tickets de um usuário específico
    /// </summary>
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<TicketResponse>>> GetByUserId(Guid userId)
    {
        try
        {
            var result = await _ticketService.GetByUserIdAsync(userId);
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
        try
        {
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
