using FluentValidation;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Regras de validação reutilizadas pelos validadores
/// </summary>
public static class CommonRules
{
    public static IRuleBuilderOptions<T, string> ValidName<T>(this IRuleBuilder<T, string> rule, int max)
        => rule
            .Must(v => !string.IsNullOrWhiteSpace(v))
            .WithMessage("Nome é obrigatório.")
            .Must(v => v is null || v.Trim().Length >= 3)
            .WithMessage("Nome deve ter no mínimo 3 caracteres.")
            .MaximumLength(max)
            .WithMessage($"Nome não pode exceder {max} caracteres.");

    public static IRuleBuilderOptions<T, string> ValidDescription<T>(this IRuleBuilder<T, string> rule, int max)
        => rule
            .Must(v => !string.IsNullOrWhiteSpace(v))
            .WithMessage("Descrição é obrigatória.")
            .Must(v => v is null || v.Trim().Length >= 10)
            .WithMessage("Descrição deve ter no mínimo 10 caracteres.")
            .MaximumLength(max)
            .WithMessage($"Descrição não pode exceder {max} caracteres.");

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty()
            .WithMessage("Email é obrigatório.")
            .EmailAddress()
            .WithMessage("Email deve ser um endereço de email válido.")
            .MaximumLength(255)
            .WithMessage("Email não pode exceder 255 caracteres.");

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule, string requiredMessage)
        => rule
            .NotEmpty()
            .WithMessage(requiredMessage)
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
            .Matches(@"[^a-zA-Z0-9]")
            .WithMessage("Senha deve conter pelo menos um caractere especial.");

    public static IRuleBuilderOptions<T, string> ValidCommentContent<T>(this IRuleBuilder<T, string> rule)
        => rule
            .Must(v => !string.IsNullOrWhiteSpace(v))
            .WithMessage("Conteúdo é obrigatório.")
            .Must(v => v is null || v.Trim().Length >= 3)
            .WithMessage("Conteúdo deve ter no mínimo 3 caracteres.")
            .MaximumLength(2000)
            .WithMessage("Conteúdo não pode exceder 2000 caracteres.");

    /// <summary>
    /// Peso entre 0 e 1 (exclusivo) com no máximo 2 casas decimais (coluna DECIMAL(3,2))
    /// </summary>
    public static IRuleBuilderOptions<T, decimal> ValidWeight<T>(this IRuleBuilder<T, decimal> rule)
        => rule
            .ExclusiveBetween(0, 1)
            .WithMessage("Peso deve estar entre 0 e 1 (exclusivo).")
            .Must(w => decimal.Round(w, 2) == w)
            .WithMessage("Peso deve ter no máximo 2 casas decimais.");
}
