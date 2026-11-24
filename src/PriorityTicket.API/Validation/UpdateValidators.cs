using FluentValidation;
using PriorityTicket.Application.Services;
using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.API.Validation;

/// <summary>
/// Validador para atualização de chamado
/// </summary>
public class UpdateTicketValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketValidator()
    {
        RuleFor(x => x.Name).ValidName(200);
        RuleFor(x => x.Description).ValidDescription(1000);
        RuleFor(x => x.Status)
            .Must(s => TicketService.ManualStatuses.Contains(s))
            .WithMessage("Status inválido. Use Aberto, Em progresso, Resolvido, Fechado ou Cancelado.");
    }
}

/// <summary>
/// Validador para atualização de usuário (role opcional)
/// </summary>
public class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.Name).ValidName(100);
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Role)
            .IsInEnum()
            .When(x => x.Role.HasValue)
            .WithMessage("Função inválida.");
    }
}

/// <summary>
/// Validador para atualização de comentário
/// </summary>
public class UpdateCommentValidator : AbstractValidator<UpdateCommentRequest>
{
    public UpdateCommentValidator()
    {
        RuleFor(x => x.Content).ValidCommentContent();
    }
}

/// <summary>
/// Validador para atualização de variável
/// </summary>
public class UpdateVariableValidator : AbstractValidator<UpdateVariableRequest>
{
    public UpdateVariableValidator()
    {
        RuleFor(x => x.Name).ValidName(100);
        RuleFor(x => x.Description).ValidDescription(500);
        RuleFor(x => x.Weight).ValidWeight();
    }
}
