using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para requisições de Ticket
/// </summary>
public class TicketValidator : AbstractValidator<CreateTicketRequest>
{
    public TicketValidator()
    {
        ValidateName();
        ValidateDescription();
        ValidateUserId();
        ValidateVariables();
    }

    /// <summary>
    /// Valida se o nome foi fornecido e atende aos critérios mínimos
    /// </summary>
    private void ValidateName()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MinimumLength(3)
            .WithMessage("Nome deve ter no mínimo 3 caracteres.")
            .MaximumLength(200)
            .WithMessage("Nome não pode exceder 200 caracteres.");
    }

    /// <summary>
    /// Valida se a descrição foi fornecida e atende aos critérios mínimos
    /// </summary>
    private void ValidateDescription()
    {
        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Descrição é obrigatória.")
            .MinimumLength(10)
            .WithMessage("Descrição deve ter no mínimo 10 caracteres.")
            .MaximumLength(1000)
            .WithMessage("Descrição não pode exceder 1000 caracteres.");
    }

    /// <summary>
    /// Valida se o UserId foi fornecido
    /// </summary>
    private void ValidateUserId()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("UserId é obrigatório.")
            .Must(id => id != Guid.Empty)
            .WithMessage("UserId deve ser um GUID válido.");
    }

    /// <summary>
    /// Valida se pelo menos uma variável foi fornecida e se as variáveis são válidas
    /// </summary>
    private void ValidateVariables()
    {
        RuleFor(x => x.Variables)
            .NotEmpty()
            .WithMessage("Pelo menos uma variável é obrigatória.")
            .Must(vars => vars != null && vars.Count > 0)
            .WithMessage("A lista de variáveis não pode estar vazia.");

        RuleForEach(x => x.Variables)
            .SetValidator(new TicketVariableValidator());
    }
}

/// <summary>
/// Validador para as variáveis dentro de um Ticket
/// </summary>
public class TicketVariableValidator : AbstractValidator<TicketVariableDto>
{
    public TicketVariableValidator()
    {
        ValidateVariableId();
        ValidateValue();
    }

    /// <summary>
    /// Valida se o VariableId foi fornecido
    /// </summary>
    private void ValidateVariableId()
    {
        RuleFor(x => x.VariableId)
            .NotEmpty()
            .WithMessage("VariableId é obrigatório.")
            .Must(id => id != Guid.Empty)
            .WithMessage("VariableId deve ser um GUID válido.");
    }

    /// <summary>
    /// Valida se o Value está entre 1 e 5
    /// </summary>
    private void ValidateValue()
    {
        RuleFor(x => x.Value)
            .InclusiveBetween(1, 5)
            .WithMessage("Valor deve estar entre 1 e 5.");
    }
}
