using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para requisições de Comentário
/// </summary>
public class CommentValidator : AbstractValidator<CreateCommentRequest>
{
    public CommentValidator()
    {
        ValidateTicketId();
        ValidateUserId();
        ValidateContent();
    }

    /// <summary>
    /// Valida se o TicketId foi fornecido
    /// </summary>
    private void ValidateTicketId()
    {
        RuleFor(x => x.TicketId)
            .NotEmpty()
            .WithMessage("TicketId é obrigatório.")
            .Must(id => id != Guid.Empty)
            .WithMessage("TicketId deve ser um GUID válido.");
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
