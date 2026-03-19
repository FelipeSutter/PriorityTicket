using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para atualizações de Ticket
/// </summary>
public class UpdateTicketValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketValidator()
    {
        ValidateName();
        ValidateDescription();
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
}

/// <summary>
/// Validador para atualizações de Usuário
/// </summary>
public class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        ValidateName();
        ValidateEmail();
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
    /// Valida se o email foi fornecido e é válido
    /// </summary>
    private void ValidateEmail()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email é obrigatório.")
            .EmailAddress()
            .WithMessage("Email deve ser um endereço de email válido.")
            .MaximumLength(255)
            .WithMessage("Email não pode exceder 255 caracteres.");
    }
}

/// <summary>
/// Validador para atualizações de Comentário
/// </summary>
public class UpdateCommentValidator : AbstractValidator<UpdateCommentRequest>
{
    public UpdateCommentValidator()
    {
        ValidateContent();
    }

    /// <summary>
    /// Valida se o conteúdo foi fornecido e atende aos critérios mínimos
    /// </summary>
    private void ValidateContent()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Conteúdo é obrigatório.")
            .MinimumLength(3)
            .WithMessage("Conteúdo deve ter no mínimo 3 caracteres.")
            .MaximumLength(2000)
            .WithMessage("Conteúdo não pode exceder 2000 caracteres.");
    }
}

/// <summary>
/// Validador para atualizações de Variável
/// </summary>
public class UpdateVariableValidator : AbstractValidator<UpdateVariableRequest>
{
    public UpdateVariableValidator()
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
