using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Repositories;

public interface ICommentRepository
{
    Task<CommentResponse> CreateAsync(CreateCommentRequest comment);
    Task<CommentResponse?> GetByIdAsync(Guid id);
    Task<IEnumerable<CommentResponse>> GetAllAsync();
    Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId);
    Task UpdateAsync(UpdateCommentRequest comment);
    Task<bool> DeleteAsync(Guid id);
}
