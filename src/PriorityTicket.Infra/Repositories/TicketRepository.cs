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
    /// Cria um novo ticket (sem as variáveis, pois serão criadas separadamente)
    /// </summary>
    public async Task<TicketResponse> CreateAsync(CreateTicketRequest ticket)
    {
        if (ticket == null)
            throw new ArgumentNullException(nameof(ticket));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<TicketResponse>(ticket.CreateTicket());

        if (result == null)
            throw new InvalidOperationException("Falha ao criar ticket.");

        return result;
    }

    /// <summary>
    /// Obtém um ticket por ID
    /// </summary>
    public async Task<TicketResponse?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<TicketResponse>(
            TicketQueries.GetById(),
            new { Id = id }
        );

        if (result == null)
            throw new InvalidOperationException("Falha ao buscar ticket por ID.");

        // Carrega as variáveis do ticket
        var variables = await _ticketVariableRepository.GetByTicketIdAsync(id);
        result.Variables = variables.ToList();

        return result;
    }

    /// <summary>
    /// Obtém todos os tickets
    /// </summary>
    public async Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page, int pageSize)
    {
        if (page < 1)
            throw new ArgumentException("Página deve ser maior que 0.", nameof(page));
        if (pageSize < 1)
            throw new ArgumentException("PageSize deve ser maior que 0.", nameof(pageSize));

        var offset = (page - 1) * pageSize;

        // Buscar total de registros
        var countResult = await _postgresRepository.QueryFirstOrDefaultAsync<dynamic>(TicketQueries.GetAllCount());
        var totalItems = (int) countResult.total;

        // Buscar dados paginados
        var result = await _postgresRepository.GetAsync<TicketResponse>(
            TicketQueries.GetAllPaginated(),
            new { PageSize = pageSize, Offset = offset }
        );

        if (result == null)
            throw new InvalidOperationException("Falha ao buscar tickets paginados.");

        // Carrega as variáveis para cada ticket
        var ticketList = result.ToList();
        foreach (var ticket in ticketList)
        {
            var variables = await _ticketVariableRepository.GetByTicketIdAsync(ticket.Id);
            ticket.Variables = variables.ToList();
        }

        var totalPages = (int) Math.Ceiling((double) totalItems / pageSize);

        return new PaginatedResponse<TicketResponse>
        {
            Data = ticketList,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }

    /// <summary>
    /// Obtém tickets de um usuário
    /// </summary>
    public async Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page, int pageSize)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));
        if (page < 1)
            throw new ArgumentException("Página deve ser maior que 0.", nameof(page));
        if (pageSize < 1)
            throw new ArgumentException("PageSize deve ser maior que 0.", nameof(pageSize));

        var offset = (page - 1) * pageSize;

        // Buscar total de registros para este usuário
        var countResult = await _postgresRepository.QueryFirstOrDefaultAsync<dynamic>(
            TicketQueries.GetByUserIdCount(),
            new { UserId = userId }
        );
        var totalItems = (int) countResult.total;

        // Buscar dados paginados
        var result = await _postgresRepository.GetAsync<TicketResponse>(
            TicketQueries.GetByUserIdPaginated(),
            new { UserId = userId, PageSize = pageSize, Offset = offset }
        );

        if (result == null)
            throw new InvalidOperationException("Falha ao buscar tickets do usuário paginados.");

        // Carrega as variáveis para cada ticket
        var ticketList = result.ToList();
        foreach (var ticket in ticketList)
        {
            var variables = await _ticketVariableRepository.GetByTicketIdAsync(ticket.Id);
            ticket.Variables = variables.ToList();
        }

        var totalPages = (int) Math.Ceiling((double) totalItems / pageSize);

        return new PaginatedResponse<TicketResponse>
        {
            Data = ticketList,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }

    /// <summary>
    /// Atualiza um ticket
    /// </summary>
    public async Task UpdateAsync(UpdateTicketRequest ticket)
    {
        if (ticket == null)
            throw new ArgumentNullException(nameof(ticket));

        await _postgresRepository.UpdateAsync<TicketResponse>(ticket.UpdateTicket());
    }

    /// <summary>
    /// Atualiza o status de um ticket
    /// </summary>
    public async Task UpdateStatusAsync(Guid ticketId, StatusEnum status, Guid? userUpdatedId = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        await _postgresRepository.UpdateAsync<TicketResponse>(
            TicketQueries.UpdateStatus(),
            new { Id = ticketId, Status = (int)status, UpdatedAt = DateTime.Now, UserUpdatedId = userUpdatedId }
        );
    }

    /// <summary>
    /// Atualiza a prioridade de um ticket
    /// </summary>
    public async Task UpdatePriorityAsync(Guid ticketId, PriorityLevelEnum priorityLevel, decimal priorityScore, StatusEnum status)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        await _postgresRepository.UpdateAsync<TicketResponse>(
            TicketQueries.UpdatePriority(),
            new { Id = ticketId, PriorityLevel = (int)priorityLevel, PriorityScore = priorityScore, Status = (int)status, UpdatedAt = DateTime.Now }
        );
    }

    /// <summary>
    /// Deleta um ticket
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        // Primeiro deleta as variáveis do ticket
        await _ticketVariableRepository.DeleteByTicketIdAsync(id);

        // Depois deleta o ticket
        var result = await _postgresRepository.DeleteAsync<TicketResponse>(
            TicketQueries.DeleteById(),
            new { Id = id }
        );

        return result > 0;
    }
}
