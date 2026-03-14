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

        // Carrega as variáveis do ticket
        var variables = await _ticketVariableRepository.GetByTicketIdAsync(result.Id);
        result.Variables = variables.ToList();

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
    public async Task<IEnumerable<TicketResponse>> GetAllAsync()
    {
        var result = await _postgresRepository.GetAsync<TicketResponse>(TicketQueries.GetAll());

        if (result == null)
            throw new InvalidOperationException("Falha ao buscar todos os tickets.");

        // Carrega as variáveis para cada ticket
        var ticketList = result.ToList();
        foreach (var ticket in ticketList)
        {
            var variables = await _ticketVariableRepository.GetByTicketIdAsync(ticket.Id);
            ticket.Variables = variables.ToList();
        }

        return ticketList;
    }

    /// <summary>
    /// Obtém tickets de um usuário
    /// </summary>
    public async Task<IEnumerable<TicketResponse>> GetByUserIdAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));

        var result = await _postgresRepository.GetAsync<TicketResponse>(
            TicketQueries.GetByUserId(),
            new { UserId = userId }
        );

        if (result == null)
            throw new InvalidOperationException("Falha ao buscar tickets do usuário.");

        // Carrega as variáveis para cada ticket
        var ticketList = result.ToList();
        foreach (var ticket in ticketList)
        {
            var variables = await _ticketVariableRepository.GetByTicketIdAsync(ticket.Id);
            ticket.Variables = variables.ToList();
        }

        return ticketList;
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
    public async Task UpdateStatusAsync(Guid ticketId, StatusEnum status, string? updatedBy = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        await _postgresRepository.UpdateAsync<TicketResponse>(
            TicketQueries.UpdateStatus(),
            new { Id = ticketId, Status = (int)status, UpdatedAt = DateTime.Now, UpdatedBy = updatedBy }
        );
    }

    /// <summary>
    /// Atualiza a prioridade de um ticket
    /// </summary>
    public async Task UpdatePriorityAsync(Guid ticketId, PriorityLevelEnum priorityLevel, decimal priorityScore)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("TicketId é obrigatório.", nameof(ticketId));

        await _postgresRepository.UpdateAsync<TicketResponse>(
            TicketQueries.UpdatePriority(),
            new { Id = ticketId, PriorityLevel = (int)priorityLevel, PriorityScore = priorityScore, UpdatedAt = DateTime.Now }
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
