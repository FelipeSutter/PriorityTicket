namespace PriorityTicket.API.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Controller para gerenciar comentários de tickets
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CommentController : ControllerBase
{
    private readonly ICommentService _commentService;
    private readonly ITokenContextService _tokenContextService;
    private readonly CommentValidator _commentValidator;
    private readonly UpdateCommentValidator _updateCommentValidator;

    public CommentController(ICommentService commentService, ITokenContextService tokenContextService)
    {
        _commentService = commentService ?? throw new ArgumentNullException(nameof(commentService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
        _commentValidator = new CommentValidator();
        _updateCommentValidator = new UpdateCommentValidator();
    }

    /// <summary>
    /// Cria um novo comentário em um ticket
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CommentResponse>> Create([FromBody] CreateCommentRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _commentValidator.ValidateAsync(request);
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

            var result = await _commentService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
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
    /// Obtém um comentário por ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<CommentResponse>> GetById(Guid id)
    {
        try
        {
            var result = await _commentService.GetByIdAsync(id);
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
    /// Obtém todos os comentários
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommentResponse>>> GetAll()
    {
        try
        {
            var result = await _commentService.GetAllAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém comentários de um ticket específico
    /// </summary>
    [HttpGet("ticket/{ticketId}")]
    public async Task<ActionResult<IEnumerable<CommentResponse>>> GetByTicketId(Guid ticketId)
    {
        try
        {
            var result = await _commentService.GetByTicketIdAsync(ticketId);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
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
    /// Atualiza um comentário
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<CommentResponse>> Update(Guid id, [FromBody] UpdateCommentRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _updateCommentValidator.ValidateAsync(request);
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
            var result = await _commentService.UpdateAsync(id, request);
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
    /// Deleta um comentário
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _commentService.DeleteAsync(id);
            if (!result)
                return NotFound(new { message = "Comentário não encontrado." });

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
