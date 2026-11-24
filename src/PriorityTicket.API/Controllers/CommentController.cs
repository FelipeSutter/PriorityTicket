using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Controller para gerenciar comentários de tickets
/// </summary>
[Authorize]
public class CommentController : ApiControllerBase
{
    private readonly ICommentService _commentService;
    private readonly ITokenContextService _tokenContextService;

    public CommentController(ICommentService commentService, ITokenContextService tokenContextService)
    {
        _commentService = commentService ?? throw new ArgumentNullException(nameof(commentService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
    }

    /// <summary>
    /// Cria um comentário em um chamado que o usuário pode acessar (autor = usuário do token)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CommentResponse>> Create([FromBody] CreateCommentRequest request)
    {
        request.UserId = _tokenContextService.GetUserId();

        if (await ValidateAsync(new CommentValidator(), request) is { } invalid)
            return invalid;

        var result = await _commentService.CreateAsync(request, _tokenContextService.GetCurrentUser());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Obtém um comentário por ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CommentResponse>> GetById(Guid id)
        => Ok(await _commentService.GetByIdAsync(id, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Lista todos os comentários (Admin)
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<CommentResponse>>> GetAll()
        => Ok(await _commentService.GetAllAsync());

    /// <summary>
    /// Lista os comentários de um chamado (do mais antigo para o mais novo)
    /// </summary>
    [HttpGet("ticket/{ticketId:guid}")]
    public async Task<ActionResult<IEnumerable<CommentResponse>>> GetByTicketId(Guid ticketId)
        => Ok(await _commentService.GetByTicketIdAsync(ticketId, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Edita um comentário (somente o autor)
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CommentResponse>> Update(Guid id, [FromBody] UpdateCommentRequest request)
    {
        if (await ValidateAsync(new UpdateCommentValidator(), request) is { } invalid)
            return invalid;

        return Ok(await _commentService.UpdateAsync(id, request, _tokenContextService.GetCurrentUser()));
    }

    /// <summary>
    /// Exclui um comentário (somente o autor)
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _commentService.DeleteAsync(id, _tokenContextService.GetCurrentUser());
        return NoContent();
    }
}
