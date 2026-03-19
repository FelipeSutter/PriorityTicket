using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para requisições de Usuário
/// </summary>
public class UserValidator : AbstractValidator<CreateUserRequest>
{
    public UserValidator()
    {
        ValidateName();
        ValidateEmail();
        ValidatePassword();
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

    /// <summary>
    /// Valida se a senha foi fornecida e atende aos critérios de segurança
    /// </summary>
    private void ValidatePassword()
    {
        RuleFor(x => x.PasswordHash)
            .NotEmpty()
            .WithMessage("Senha é obrigatória.")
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
}
