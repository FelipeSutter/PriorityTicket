using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para requisições de Variável
/// </summary>
public class VariableValidator : AbstractValidator<CreateVariableRequest>
{
    public VariableValidator()
    {
        ValidateName();
        ValidateDescription();
        ValidateWeight();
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
            .MaximumLength(100)
            .WithMessage("Nome não pode exceder 100 caracteres.");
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
            .MaximumLength(500)
            .WithMessage("Descrição não pode exceder 500 caracteres.");
    }

    /// <summary>
    /// Valida se o peso está entre 0 e 1 (0% a 100%)
    /// </summary>
    private void ValidateWeight()
    {
        RuleFor(x => x.Weight)
            .NotEmpty()
            .WithMessage("Peso é obrigatório.")
            .ExclusiveBetween(0, 1)
            .WithMessage("Peso deve estar entre 0 e 1 (0% a 100%).");
    }
}
