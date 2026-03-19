using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar comentários
/// </summary>
public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IUserRepository _userRepository;

    public CommentService(
        ICommentRepository commentRepository,
        ITicketRepository ticketRepository,
        IUserRepository userRepository
    )
    {
        _commentRepository = commentRepository ?? throw new ArgumentNullException(nameof(commentRepository));
        _ticketRepository = ticketRepository ?? throw new ArgumentNullException(nameof(ticketRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
    }

    /// <summary>
    /// Cria um novo comentário
    /// </summary>
    public async Task<CommentResponse> CreateAsync(CreateCommentRequest request)
    {
        // Valida se o ticket existe
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{request.TicketId}' não encontrado.");

        // Valida se o usuário existe
        var user = await _userRepository.GetByIdAsync(request.UserId);
        if (user == null)
            throw new KeyNotFoundException($"Usuário com ID '{request.UserId}' não encontrado.");

        // Cria o comentário
        var result = await _commentRepository.CreateAsync(request);
        return result;
    }

    /// <summary>
    /// Obtém um comentário por ID
    /// </summary>
    public async Task<CommentResponse> GetByIdAsync(Guid id)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment == null)
            throw new KeyNotFoundException($"Comentário com ID '{id}' não encontrado.");

        return comment;
    }

    /// <summary>
    /// Obtém todos os comentários
    /// </summary>
    public async Task<IEnumerable<CommentResponse>> GetAllAsync()
    {
        var comments = await _commentRepository.GetAllAsync();
        return comments;
    }

    /// <summary>
    /// Obtém comentários de um ticket
    /// </summary>
    public async Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId)
    {
        // Valida se o ticket existe
        var ticket = await _ticketRepository.GetByIdAsync(ticketId);
        if (ticket == null)
            throw new KeyNotFoundException($"Ticket com ID '{ticketId}' não encontrado.");

        var comments = await _commentRepository.GetByTicketIdAsync(ticketId);
        return comments;
    }

    /// <summary>
    /// Atualiza um comentário
    /// </summary>
    public async Task<CommentResponse> UpdateAsync(Guid id, UpdateCommentRequest request)
    {
        // Verifica se o comentário existe
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment == null)
            throw new KeyNotFoundException($"Comentário com ID '{id}' não encontrado.");

        request.Id = id;
        await _commentRepository.UpdateAsync(request);

        // Retorna o comentário atualizado
        var updatedComment = await _commentRepository.GetByIdAsync(id);
        return updatedComment!;
    }

    /// <summary>
    /// Deleta um comentário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var comment = await _commentRepository.GetByIdAsync(id);
        if (comment == null)
            throw new KeyNotFoundException($"Comentário com ID '{id}' não encontrado.");

        return await _commentRepository.DeleteAsync(id);
    }
}
