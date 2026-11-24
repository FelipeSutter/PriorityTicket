using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Controller para gerenciar variáveis de priorização
/// </summary>
[Authorize]
public class VariableController : ApiControllerBase
{
    private readonly IVariableService _variableService;

    public VariableController(IVariableService variableService)
    {
        _variableService = variableService ?? throw new ArgumentNullException(nameof(variableService));
    }

    /// <summary>
    /// Cria uma variável (Admin). A soma dos pesos das variáveis ativas não pode passar de 1.00.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<VariableResponse>> Create([FromBody] CreateVariableRequest request)
    {
        if (await ValidateAsync(new VariableValidator(), request) is { } invalid)
            return invalid;

        var result = await _variableService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Obtém uma variável ativa por ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VariableResponse>> GetById(Guid id)
        => Ok(await _variableService.GetByIdAsync(id));

    /// <summary>
    /// Lista as variáveis ativas
    /// </summary>
    [HttpGet("list")]
    public async Task<ActionResult<IEnumerable<VariableResponse>>> GetAll()
        => Ok(await _variableService.GetAllAsync());

    /// <summary>
    /// Atualiza uma variável (Admin)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<VariableResponse>> Update(Guid id, [FromBody] UpdateVariableRequest request)
    {
        if (await ValidateAsync(new UpdateVariableValidator(), request) is { } invalid)
            return invalid;

        return Ok(await _variableService.UpdateAsync(id, request));
    }

    /// <summary>
    /// Exclui uma variável (Admin). Exclusão lógica: os chamados já criados continuam com ela.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _variableService.DeleteAsync(id);
        return NoContent();
    }
}
