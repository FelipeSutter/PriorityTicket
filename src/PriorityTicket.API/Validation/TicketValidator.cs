using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para criação de chamado
/// </summary>
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    public TicketValidator()
    {
        RuleFor(x => x.Name).ValidName(200);
        RuleFor(x => x.Description).ValidDescription(1000);

        RuleFor(x => x.Variables)
            .NotEmpty()
            .WithMessage("Pelo menos uma variável é obrigatória.")
            .Must(vars => vars.Select(v => v.VariableId).Distinct().Count() == vars.Count)
            .WithMessage("Cada variável só pode ser informada uma vez.");

        RuleForEach(x => x.Variables).SetValidator(new TicketVariableValidator());
    }
}

/// <summary>
/// Validador para as variáveis dentro de um chamado
/// </summary>
public class TicketVariableValidator : AbstractValidator<TicketVariableDto>
{
    public TicketVariableValidator()
    {
        RuleFor(x => x.VariableId)
            .NotEmpty()
            .WithMessage("VariableId é obrigatório.");

        RuleFor(x => x.Value)
            .InclusiveBetween(1, 5)
            .WithMessage("Valor deve estar entre 1 e 5.");
    }
}
