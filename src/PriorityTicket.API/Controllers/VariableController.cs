namespace PriorityTicket.API.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PriorityTicket.API.Validation;
using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Controller para gerenciar variáveis de priorização
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VariableController : ControllerBase
{
    private readonly IVariableService _variableService;
    private readonly VariableValidator _variableValidator;
    private readonly UpdateVariableValidator _updateVariableValidator;

    public VariableController(IVariableService variableService)
    {
        _variableService = variableService ?? throw new ArgumentNullException(nameof(variableService));
        _variableValidator = new VariableValidator();
        _updateVariableValidator = new UpdateVariableValidator();
    }

    /// <summary>
    /// Cria uma nova variável
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<VariableResponse>> Create([FromBody] CreateVariableRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _variableValidator.ValidateAsync(request);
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
            var result = await _variableService.CreateAsync(request);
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
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtém uma variável por ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<VariableResponse>> GetById(Guid id)
    {
        try
        {
            var result = await _variableService.GetByIdAsync(id);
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
    /// Obtém todas as variáveis
    /// </summary>
    [HttpGet("list")]
    public async Task<ActionResult<IEnumerable<VariableResponse>>> GetAll()
    {
        try
        {
            var result = await _variableService.GetAllAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Atualiza uma variável
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<VariableResponse>> Update(Guid id, [FromBody] UpdateVariableRequest request)
    {
        // Valida o request usando FluentValidation
        var validationResult = await _updateVariableValidator.ValidateAsync(request);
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
            var result = await _variableService.UpdateAsync(id, request);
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
    /// Deleta uma variável
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _variableService.DeleteAsync(id);
            if (!result)
                return NotFound(new { message = "Variável não encontrada." });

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
