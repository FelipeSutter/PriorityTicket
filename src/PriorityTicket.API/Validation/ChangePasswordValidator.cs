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
        ValidateCurrentPassword();
        ValidateNewPassword();
        ValidateConfirmPassword();
        ValidatePasswordsDifferent();
    }

    /// <summary>
    /// Valida se a senha atual foi fornecida
    /// </summary>
    private void ValidateCurrentPassword()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("Senha atual é obrigatória.");
    }

    /// <summary>
    /// Valida se a nova senha foi fornecida e atende aos critérios de segurança
    /// </summary>
    private void ValidateNewPassword()
    {
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("Senha nova é obrigatória.")
            .MinimumLength(6)
            .WithMessage("Senha deve ter no mínimo 6 caracteres.")
            .MaximumLength(128)
            .WithMessage("Senha não pode exceder 128 caracteres.")
            .Matches(@"[A-Z]")
            .WithMessage("Senha deve conter pelo menos uma letra maiúscula.")
            .Matches(@"[a-z]")
            .WithMessage("Senha deve conter pelo menos uma letra minúscula.")
            .Matches(@"[0-9]")
            .WithMessage("Senha deve conter pelo menos um dígito.")
            .Matches(@"[!@#$%^&*()_+=\[\]{};':"",.<>?/\\|`~-]")
            .WithMessage("Senha deve conter pelo menos um caractere especial.");
    }

    /// <summary>
    /// Valida se a confirmação de senha foi fornecida
    /// </summary>
    private void ValidateConfirmPassword()
    {
        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
            .WithMessage("Confirmação de senha é obrigatória.")
            .Equal(x => x.NewPassword)
            .WithMessage("As senhas devem coincidir.");
    }

    /// <summary>
    /// Valida se a nova senha é diferente da senha atual
    /// </summary>
    private void ValidatePasswordsDifferent()
    {
        RuleFor(x => x.NewPassword)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("A nova senha deve ser diferente da senha atual.");
    }
}
