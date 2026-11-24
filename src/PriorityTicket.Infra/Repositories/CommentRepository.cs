using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de comentários usando Dapper. Retorna null quando o registro não existe.
/// </summary>
public class CommentRepository : ICommentRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public CommentRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    public async Task<CommentResponse> CreateAsync(CreateCommentRequest comment)
    {
        ArgumentNullException.ThrowIfNull(comment);

        var id = await _postgresRepository.QueryFirstOrDefaultAsync<Guid>(CommentQueries.Create, new
        {
            comment.TicketId,
            comment.UserId,
            comment.Content
        });

        return (id == Guid.Empty ? null : await GetByIdAsync(id))
            ?? throw new InvalidOperationException("Falha ao criar comentário.");
    }

    public Task<CommentResponse?> GetByIdAsync(Guid id)
        => _postgresRepository.QueryFirstOrDefaultAsync<CommentResponse>(CommentQueries.GetById, new { Id = id });

    public Task<IEnumerable<CommentResponse>> GetAllAsync()
        => _postgresRepository.GetAsync<CommentResponse>(CommentQueries.GetAll);

    public Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId)
        => _postgresRepository.GetAsync<CommentResponse>(CommentQueries.GetByTicketId, new { TicketId = ticketId });

    public async Task UpdateAsync(UpdateCommentRequest comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        await _postgresRepository.ExecuteAsync(CommentQueries.Update, new { comment.Id, comment.Content });
    }

    public async Task<bool> DeleteAsync(Guid id)
        => await _postgresRepository.ExecuteAsync(CommentQueries.DeleteById, new { Id = id }) > 0;
}
