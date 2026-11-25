using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Controller para gerenciar tickets (chamados)
/// </summary>
[Authorize]
public class TicketController : ApiControllerBase
{
    private const string StaffRoles = "Analyst,Admin";

    private readonly ITicketService _ticketService;
    private readonly ITokenContextService _tokenContextService;

    public TicketController(ITicketService ticketService, ITokenContextService tokenContextService)
    {
        _ticketService = ticketService ?? throw new ArgumentNullException(nameof(ticketService));
        _tokenContextService = tokenContextService ?? throw new ArgumentNullException(nameof(tokenContextService));
    }

    /// <summary>
    /// Cria um chamado (o criador é o usuário do token). A priorização acontece em segundo plano.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create([FromBody] CreateTicketRequest request)
    {
        request.UserId = _tokenContextService.GetUserId();

        if (await ValidateAsync(new TicketValidator(), request) is { } invalid)
            return invalid;

        var result = await _ticketService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Obtém um chamado por ID (usuário comum só acessa os próprios)
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketResponse>> GetById(Guid id)
        => Ok(await _ticketService.GetByIdAsync(id, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Lista todos os chamados no ranking de prioridade (Analista/Admin), com filtros opcionais
    /// </summary>
    [HttpGet]
    [Authorize(Roles = StaffRoles)]
    public async Task<ActionResult<PaginatedResponse<TicketResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] StatusEnum? status = null,
        [FromQuery] PriorityLevelEnum? priorityLevel = null,
        [FromQuery] string? search = null)
        => Ok(await _ticketService.GetAllAsync(page, pageSize, BuildFilter(status, priorityLevel, search)));

    /// <summary>
    /// Lista os chamados criados pelo usuário autenticado, com filtros opcionais
    /// </summary>
    [HttpGet("user")]
    public async Task<ActionResult<PaginatedResponse<TicketResponse>>> GetByUser(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] StatusEnum? status = null,
        [FromQuery] PriorityLevelEnum? priorityLevel = null,
        [FromQuery] string? search = null)
        => Ok(await _ticketService.GetByUserIdAsync(
            _tokenContextService.GetUserId(), page, pageSize, BuildFilter(status, priorityLevel, search)));

    /// <summary>
    /// Atualiza o chamado e o atribui a quem alterou (Analista/Admin que não seja o criador).
    /// "Aberto" devolve o chamado para a fila; Fechado e Cancelado são definitivos.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = StaffRoles)]
    public async Task<ActionResult<TicketResponse>> Update(Guid id, [FromBody] UpdateTicketRequest request)
    {
        if (await ValidateAsync(new UpdateTicketValidator(), request) is { } invalid)
            return invalid;

        return Ok(await _ticketService.UpdateAsync(id, request, _tokenContextService.GetCurrentUser()));
    }

    /// <summary>
    /// Recalcula a prioridade com os pesos atuais das variáveis (Analista/Admin).
    /// Chamados pendentes de priorização ou finalizados retornam 409.
    /// </summary>
    [HttpPost("{id:guid}/reprioritize")]
    [Authorize(Roles = StaffRoles)]
    public async Task<ActionResult<TicketResponse>> Reprioritize(Guid id)
        => Ok(await _ticketService.ReprioritizeAsync(id, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Histórico de status do chamado: cada mudança, quem a fez (null = sistema) e o período do status
    /// </summary>
    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IEnumerable<TicketStatusLogResponse>>> GetHistory(Guid id)
        => Ok(await _ticketService.GetHistoryAsync(id, _tokenContextService.GetCurrentUser()));

    /// <summary>
    /// Exclui um chamado (Admin)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _ticketService.DeleteAsync(id);
        return NoContent();
    }

    private static TicketFilter BuildFilter(StatusEnum? status, PriorityLevelEnum? priorityLevel, string? search)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value))
            throw new ArgumentException("Status inválido.");
        if (priorityLevel.HasValue && !Enum.IsDefined(priorityLevel.Value))
            throw new ArgumentException("Nível de prioridade inválido.");
        if (search?.Length > 200)
            throw new ArgumentException("A busca não pode exceder 200 caracteres.");

        return new TicketFilter { Status = status, PriorityLevel = priorityLevel, Search = search };
    }
}
