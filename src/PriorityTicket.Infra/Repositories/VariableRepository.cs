using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Infra.Data.Queries;

namespace PriorityTicket.Infra.Repositories;

/// <summary>
/// Repositório de variáveis usando Dapper (somente variáveis ativas)
/// </summary>
public class VariableRepository : IVariableRepository
{
    private readonly IPostgresRepository _postgresRepository;

    public VariableRepository(IPostgresRepository postgresRepository)
    {
        _postgresRepository = postgresRepository ?? throw new ArgumentNullException(nameof(postgresRepository));
    }

    public async Task<VariableResponse> CreateAsync(CreateVariableRequest variable)
    {
        ArgumentNullException.ThrowIfNull(variable);

        var result = await _postgresRepository.QueryFirstOrDefaultAsync<VariableResponse>(VariableQueries.Create, new
        {
            variable.Name,
            variable.Description,
            variable.Weight
        });

        return result ?? throw new InvalidOperationException("Falha ao criar variável.");
    }

    public Task<VariableResponse?> GetByIdAsync(Guid id)
        => _postgresRepository.QueryFirstOrDefaultAsync<VariableResponse>(VariableQueries.GetById, new { Id = id });

    public Task<IEnumerable<VariableResponse>> GetAllAsync()
        => _postgresRepository.GetAsync<VariableResponse>(VariableQueries.GetAll);

    public async Task<IEnumerable<VariableResponse>> GetByIdListAsync(IEnumerable<Guid> ids)
    {
        var idArray = ids?.Distinct().ToArray() ?? Array.Empty<Guid>();
        if (idArray.Length == 0)
            return Enumerable.Empty<VariableResponse>();

        return await _postgresRepository.GetAsync<VariableResponse>(VariableQueries.GetByIdList, new { Ids = idArray });
    }

    public async Task UpdateAsync(UpdateVariableRequest variable)
    {
        ArgumentNullException.ThrowIfNull(variable);

        await _postgresRepository.ExecuteAsync(VariableQueries.Update, new
        {
            variable.Id,
            variable.Name,
            variable.Description,
            variable.Weight
        });
    }

    public async Task<bool> DeleteAsync(Guid id)
        => await _postgresRepository.ExecuteAsync(VariableQueries.SoftDelete, new { Id = id }) > 0;

    public async Task<bool> NameExistsAsync(string name, Guid? ignoreId = null)
    {
        var query = VariableQueries.NameExists + (ignoreId.HasValue ? " AND id <> @IgnoreId;" : ";");
        var count = await _postgresRepository.QueryFirstOrDefaultAsync<int>(query, new { Name = name, IgnoreId = ignoreId ?? Guid.Empty });
        return count > 0;
    }

    public async Task<decimal> GetActiveWeightSumAsync(Guid? ignoreId = null)
    {
        var query = VariableQueries.ActiveWeightSum + (ignoreId.HasValue ? " AND id <> @IgnoreId;" : ";");
        return await _postgresRepository.QueryFirstOrDefaultAsync<decimal>(query, new { IgnoreId = ignoreId ?? Guid.Empty });
    }
}
