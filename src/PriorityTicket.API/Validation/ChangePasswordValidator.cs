using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para alteração de senha de usuário
/// </summary>
public class ChangePasswordValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("Senha atual é obrigatória.");

        RuleFor(x => x.NewPassword).ValidPassword("Senha nova é obrigatória.");

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
            .WithMessage("Confirmação de senha é obrigatória.")
            .Equal(x => x.NewPassword)
            .WithMessage("As senhas devem coincidir.");

        RuleFor(x => x.NewPassword)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("A nova senha deve ser diferente da senha atual.");
    }
}
