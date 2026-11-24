using PriorityTicket.Domain.DTOs;

namespace PriorityTicket.Domain.Interfaces.Services;

public interface ICommentService
{
    Task<CommentResponse> CreateAsync(CreateCommentRequest request, CurrentUser currentUser);
    Task<CommentResponse> GetByIdAsync(Guid id, CurrentUser currentUser);
    Task<IEnumerable<CommentResponse>> GetAllAsync();
    Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId, CurrentUser currentUser);
    Task<CommentResponse> UpdateAsync(Guid id, UpdateCommentRequest request, CurrentUser currentUser);
    Task<bool> DeleteAsync(Guid id, CurrentUser currentUser);
}
