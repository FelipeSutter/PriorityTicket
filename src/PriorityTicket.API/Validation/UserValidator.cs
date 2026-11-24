using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para cadastro de usuário
/// </summary>
public class UserValidator : AbstractValidator<CreateUserRequest>
{
    public UserValidator()
    {
        RuleFor(x => x.Name).ValidName(100);
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Role).IsInEnum().WithMessage("Função inválida.");
        RuleFor(x => x.PasswordHash).ValidPassword("Senha é obrigatória.").OverridePropertyName("Password");
    }
}
