using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Exceptions;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar comentários.
/// Comenta quem pode ver o chamado (criador, analistas e admins);
/// só o autor edita ou exclui o próprio comentário.
/// </summary>
public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    private readonly ITicketRepository _ticketRepository;

    public CommentService(ICommentRepository commentRepository, ITicketRepository ticketRepository)
    {
        _commentRepository = commentRepository ?? throw new ArgumentNullException(nameof(commentRepository));
        _ticketRepository = ticketRepository ?? throw new ArgumentNullException(nameof(ticketRepository));
    }

    public async Task<CommentResponse> CreateAsync(CreateCommentRequest request, CurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureCanAccessTicketAsync(request.TicketId, currentUser);

        request.UserId = currentUser.Id;
        request.Content = request.Content.Trim();
        return await _commentRepository.CreateAsync(request);
    }

    public async Task<CommentResponse> GetByIdAsync(Guid id, CurrentUser currentUser)
    {
        var comment = await GetExistingAsync(id);
        await EnsureCanAccessTicketAsync(comment.TicketId, currentUser);
        return comment;
    }

    public Task<IEnumerable<CommentResponse>> GetAllAsync() => _commentRepository.GetAllAsync();

    public async Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId, CurrentUser currentUser)
    {
        await EnsureCanAccessTicketAsync(ticketId, currentUser);
        return await _commentRepository.GetByTicketIdAsync(ticketId);
    }

    public async Task<CommentResponse> UpdateAsync(Guid id, UpdateCommentRequest request, CurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(request);

        var comment = await GetExistingAsync(id);
        EnsureIsAuthor(comment, currentUser, "editar");

        request.Id = id;
        request.Content = request.Content.Trim();
        await _commentRepository.UpdateAsync(request);

        return await GetExistingAsync(id);
    }

    public async Task<bool> DeleteAsync(Guid id, CurrentUser currentUser)
    {
        var comment = await GetExistingAsync(id);
        EnsureIsAuthor(comment, currentUser, "excluir");

        return await _commentRepository.DeleteAsync(id);
    }

    private async Task<CommentResponse> GetExistingAsync(Guid id)
        => await _commentRepository.GetByIdAsync(id)
           ?? throw new KeyNotFoundException($"Comentário com ID '{id}' não encontrado.");

    private async Task EnsureCanAccessTicketAsync(Guid ticketId, CurrentUser currentUser)
    {
        var ticket = await _ticketRepository.GetByIdAsync(ticketId)
            ?? throw new KeyNotFoundException($"Ticket com ID '{ticketId}' não encontrado.");

        if (!currentUser.IsStaff && ticket.UserId != currentUser.Id)
            throw new ForbiddenAccessException("Você não tem permissão para acessar este chamado.");
    }

    private static void EnsureIsAuthor(CommentResponse comment, CurrentUser currentUser, string action)
    {
        if (comment.UserId != currentUser.Id)
            throw new ForbiddenAccessException($"Você só pode {action} os seus próprios comentários.");
    }
}
