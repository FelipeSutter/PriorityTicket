using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de variáveis usando Dapper
/// </summary>
public class VariableRepository : IVariableRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public VariableRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    /// <summary>
    /// Cria uma nova variável
    /// </summary>
    public async Task<VariableResponse> CreateAsync(CreateVariableRequest variable)
    {
        if (variable == null)
            throw new ArgumentNullException(nameof(variable));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<VariableResponse>(variable.CreateVariable());

        return result ?? throw new InvalidOperationException("Falha ao criar variável.");
    }

    /// <summary>
    /// Obtém uma variável por ID
    /// </summary>
    public async Task<VariableResponse?> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<VariableResponse>(VariableQueries.GetById(), new { Id = id });

        return result ?? throw new InvalidOperationException("Falha ao buscar variável por ID.");
    }

    /// <summary>
    /// Obtém todas as variáveis
    /// </summary>
    public async Task<IEnumerable<VariableResponse>> GetAllAsync()
    {
        var result = await _postgresRepository.GetAsync<VariableResponse>(VariableQueries.GetAll());

        return result ?? throw new InvalidOperationException("Falha ao buscar todas as variáveis.");
    }

    /// <summary>
    /// Obtém múltiplas variáveis por uma lista de IDs
    /// </summary>
    public async Task<IEnumerable<VariableResponse>> GetByIdListAsync(IEnumerable<Guid> ids)
    {
        if (ids == null || !ids.Any())
            throw new ArgumentException("Lista de IDs é obrigatória.", nameof(ids));

        var result = await _postgresRepository.GetAsync<VariableResponse>(
            VariableQueries.GetByIdList(),
            new { Ids = ids.ToArray() }
        );

        return result ?? new List<VariableResponse>();
    }

    /// <summary>
    /// Atualiza uma variável
    /// </summary>
    public async Task UpdateAsync(UpdateVariableRequest variable)
    {
        if (variable == null)
            throw new ArgumentNullException(nameof(variable));

        await _postgresRepository.UpdateAsync<VariableResponse>(variable.UpdateVariable());
    }

    /// <summary>
    /// Deleta uma variável
    /// </summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID é obrigatório.", nameof(id));

        var result = await _postgresRepository.DeleteAsync<VariableResponse>(VariableQueries.DeleteById(), new { Id = id });
        return result > 0;
    }

    /// <summary>
    /// Verifica se um nome de variável já existe
    /// </summary>
    public async Task<bool> NameExistsAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Nome é obrigatório.", nameof(name));

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<VariableResponse>(VariableQueries.GetByName(), new { Name = name });

        return result != null;
    }
}
