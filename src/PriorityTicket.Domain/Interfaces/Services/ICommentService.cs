using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

/// <summary>
/// Contrato para o serviço de aplicação de comentários
/// </summary>
public interface ICommentService
{
    Task<CommentResponse> CreateAsync(CreateCommentRequest request);
    Task<CommentResponse> GetByIdAsync(Guid id);
    Task<IEnumerable<CommentResponse>> GetAllAsync();
    Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId);
    Task<CommentResponse> UpdateAsync(Guid id, UpdateCommentRequest request);
    Task<bool> DeleteAsync(Guid id);
}
