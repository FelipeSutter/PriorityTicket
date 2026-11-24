using FluentValidation;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para criação de comentário
/// </summary>
public class CommentValidator : AbstractValidator<CreateCommentRequest>
{
    public CommentValidator()
    {
        RuleFor(x => x.TicketId)
            .NotEmpty()
            .WithMessage("TicketId é obrigatório.");

        RuleFor(x => x.Content).ValidCommentContent();
    }
}
