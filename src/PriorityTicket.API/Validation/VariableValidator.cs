using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para criação de variável
/// </summary>
public class VariableValidator : AbstractValidator<CreateVariableRequest>
{
    public VariableValidator()
    {
        RuleFor(x => x.Name).ValidName(100);
        RuleFor(x => x.Description).ValidDescription(500);
        RuleFor(x => x.Weight).ValidWeight();
    }
}
