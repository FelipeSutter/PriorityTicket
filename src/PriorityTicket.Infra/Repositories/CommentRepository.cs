using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de comentários usando Dapper
/// </summary>
public class CommentRepository : ICommentRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public CommentRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    /// <summary>
    /// Cria um novo comentário
    /// </summary>
    public async Task<CommentResponse> CreateAsync(CreateCommentRequest comment)
    {
        if (comment == null)
            throw new ArgumentNullException(nameof(comment));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<CommentResponse>(comment.CreateComment());

        return result ?? throw new InvalidOperationException("Falha ao criar comentário.");
    }

    /// <summary>
    /// Obtém um comentário por ID
    /// </summary>
    public async Task<CommentResponse?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<CommentResponse>(CommentQueries.GetById(), new { Id = id });

        return result ?? throw new InvalidOperationException("Falha ao buscar comentário por ID.");
    }

    /// <summary>
    /// Obtém todos os comentários
    /// </summary>
    public async Task<IEnumerable<CommentResponse>> GetAllAsync()
    {
        var result = await _postgresRepository.GetAsync<CommentResponse>(CommentQueries.GetAll());

        return result ?? throw new InvalidOperationException("Falha ao buscar todos os comentários.");
    }

    /// <summary>
    /// Obtém comentários de um ticket
    /// </summary>
    public async Task<IEnumerable<CommentResponse>> GetByTicketIdAsync(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        var result = await _postgresRepository.GetAsync<CommentResponse>(
            CommentQueries.GetByTicketId(),
            new { TicketId = ticketId }
        );

        return result ?? new List<CommentResponse>();
    }

    /// <summary>
    /// Atualiza um comentário
    /// </summary>
    public async Task UpdateAsync(UpdateCommentRequest comment)
    {
        if (comment == null)
            throw new ArgumentNullException(nameof(comment));

        await _postgresRepository.UpdateAsync<CommentResponse>(comment.UpdateComment());
    }

    /// <summary>
    /// Deleta um comentário
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.DeleteAsync<CommentResponse>(CommentQueries.DeleteById(), new { Id = id });

        return result > 0;
    }
}
