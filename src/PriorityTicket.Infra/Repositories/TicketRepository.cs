using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de tickets usando Dapper
/// </summary>
public class TicketRepository : ITicketRepository
{
    private readonly IPostgresRepository _postgresRepository;
    private readonly ITicketVariableRepository _ticketVariableRepository;

    public TicketRepository(IPostgresRepository postgresRepository, ITicketVariableRepository ticketVariableRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
        _ticketVariableRepository = ticketVariableRepository ?? throw new ArgumentNullException(nameof(ticketVariableRepository));
    }

    /// <summary>
    /// Cria o ticket com status PendingPrioritization (as variáveis são criadas separadamente)
    /// </summary>
    public async Task<TicketResponse> CreateAsync(CreateTicketRequest ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        var id = await _postgresRepository.QueryFirstOrDefaultAsync<Guid>(TicketQueries.Create, new
        {
            ticket.UserId,
            ticket.Name,
            ticket.Description,
            Status = (int)StatusEnum.PendingPrioritization,
            PriorityLevel = (int)PriorityLevelEnum.NotPrioritized
        });

        if (id == Guid.Empty)
            throw new InvalidOperationException("Falha ao criar ticket.");

        return (await GetByIdAsync(id))!;
    }

    /// <summary>
    /// Obtém um ticket por ID com as variáveis (null quando não existe)
    /// </summary>
    public async Task<TicketResponse?> GetByIdAsync(Guid id)
    {
        var result = await _postgresRepository.QueryFirstOrDefaultAsync<TicketResponse>(TicketQueries.GetById, new { Id = id });
        if (result is null)
            return null;

        result.Variables = (await _ticketVariableRepository.GetByTicketIdAsync(id)).ToList();
        return result;
    }

    /// <summary>
    /// Lista paginada com filtros aplicados no banco
    /// </summary>
    public async Task<PaginatedResponse<TicketResponse>> GetPagedAsync(int page, int pageSize, TicketFilter filter, Guid? userId = null)
    {
        filter ??= new TicketFilter();
        var search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();

        var (pageQuery, countQuery) = TicketQueries.BuildPaged(
            byUser: userId.HasValue,
            byStatus: filter.Status.HasValue,
            byPriority: filter.PriorityLevel.HasValue,
            bySearch: search is not null);

        var parameters = new
        {
            UserId = userId ?? Guid.Empty,
            Status = filter.Status.HasValue ? (int)filter.Status.Value : 0,
            PriorityLevel = filter.PriorityLevel.HasValue ? (int)filter.PriorityLevel.Value : 0,
            Search = search is null ? string.Empty : $"%{EscapeLike(search)}%",
            PageSize = pageSize,
            Offset = (page - 1) * pageSize
        };

        var totalItems = (int)await _postgresRepository.QueryFirstOrDefaultAsync<long>(countQuery, parameters);
        var tickets = (await _postgresRepository.GetAsync<TicketResponse>(pageQuery, parameters)).ToList();

        // Carrega as variáveis de todos os tickets da página em uma única consulta
        if (tickets.Count > 0)
        {
            var variables = (await _ticketVariableRepository.GetByTicketIdsAsync(tickets.Select(t => t.Id)))
                .GroupBy(v => v.TicketId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var ticket in tickets)
                ticket.Variables = variables.TryGetValue(ticket.Id, out var list) ? list : new();
        }

        var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

        return new PaginatedResponse<TicketResponse>
        {
            Data = tickets,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }

    public async Task UpdateAsync(UpdateTicketRequest ticket, Guid? userUpdatedId)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        await _postgresRepository.ExecuteAsync(TicketQueries.Update, new
        {
            ticket.Id,
            ticket.Name,
            ticket.Description,
            Status = (int)ticket.Status,
            UserUpdatedId = userUpdatedId
        });
    }

    public async Task UpdatePriorityAsync(Guid ticketId, PriorityLevelEnum priorityLevel, decimal priorityScore, StatusEnum status)
    {
        await _postgresRepository.ExecuteAsync(TicketQueries.UpdatePriority, new
        {
            Id = ticketId,
            PriorityLevel = (int)priorityLevel,
            PriorityScore = priorityScore,
            Status = (int)status
        });
    }

    /// <summary>
    /// Exclui o ticket (variáveis, comentários e logs são removidos em cascata)
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
        => await _postgresRepository.ExecuteAsync(TicketQueries.DeleteById, new { Id = id }) > 0;

    private static string EscapeLike(string value)
        => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
