using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace PriorityTicket.API.Controllers;

/// <summary>
/// Base dos controllers: rota api/[controller] e helper de validação com FluentValidation.
/// As exceções são tratadas globalmente pelo ApiExceptionFilter.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Valida o request e devolve 400 { message, errors } quando inválido (ou null quando válido)
    /// </summary>
    protected async Task<ActionResult?> ValidateAsync<T>(IValidator<T> validator, T request)
    {
        var result = await validator.ValidateAsync(request);
        if (result.IsValid)
            return null;

        return BadRequest(new
        {
            message = result.Errors[0].ErrorMessage,
            errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToList())
        });
    }
}
