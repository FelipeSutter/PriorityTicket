using PriorityTicket.Domain.DTOs;
using PriorityTicket.Domain.Enums;
using PriorityTicket.Domain.Exceptions;
using PriorityTicket.Domain.Interfaces.Repositories;
using PriorityTicket.Domain.Interfaces.Services;

namespace PriorityTicket.Application.Services;

/// <summary>
/// Serviço de aplicação para gerenciar tickets
/// </summary>
public class TicketService : ITicketService
{
    /// <summary>
    /// Status que analistas/administradores podem definir manualmente
    /// (PendingPrioritization e Reprioritized são definidos pelo sistema)
    /// </summary>
    public static readonly IReadOnlySet<StatusEnum> ManualStatuses = new HashSet<StatusEnum>
    {
        StatusEnum.Open, StatusEnum.InProgress, StatusEnum.Resolved, StatusEnum.Closed, StatusEnum.Cancelled
    };

    /// <summary>
    /// Status de chamados finalizados (não podem ser repriorizados)
    /// </summary>
    public static readonly IReadOnlySet<StatusEnum> FinishedStatuses = new HashSet<StatusEnum>
    {
        StatusEnum.Resolved, StatusEnum.Closed, StatusEnum.Cancelled
    };

    /// <summary>
    /// Status de encerramento definitivo: o chamado não pode mais ser alterado
    /// </summary>
    public static readonly IReadOnlySet<StatusEnum> FinalStatuses = new HashSet<StatusEnum>
    {
        StatusEnum.Closed, StatusEnum.Cancelled
    };

    private const int MaxPageSize = 100;

    private readonly ITicketRepository _ticketRepository;
    private readonly ITicketVariableRepository _ticketVariableRepository;
    private readonly IVariableRepository _variableRepository;
    private readonly IPrioritizationService _prioritizationService;
    private readonly ITicketPrioritizationQueue _prioritizationQueue;
    private readonly ITicketStatusLogRepository _ticketStatusLogRepository;
    private readonly ITicketCacheService _cache;

    public TicketService(
        ITicketRepository ticketRepository,
        ITicketVariableRepository ticketVariableRepository,
        IVariableRepository variableRepository,
        IPrioritizationService prioritizationService,
        ITicketPrioritizationQueue prioritizationQueue,
        ITicketStatusLogRepository ticketStatusLogRepository,
        ITicketCacheService cache)
    {
        _ticketRepository = ticketRepository ?? throw new ArgumentNullException(nameof(ticketRepository));
        _ticketVariableRepository = ticketVariableRepository ?? throw new ArgumentNullException(nameof(ticketVariableRepository));
        _variableRepository = variableRepository ?? throw new ArgumentNullException(nameof(variableRepository));
        _prioritizationService = prioritizationService ?? throw new ArgumentNullException(nameof(prioritizationService));
        _prioritizationQueue = prioritizationQueue ?? throw new ArgumentNullException(nameof(prioritizationQueue));
        _ticketStatusLogRepository = ticketStatusLogRepository ?? throw new ArgumentNullException(nameof(ticketStatusLogRepository));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Cria um novo ticket com variáveis (retorna imediatamente; a priorização é assíncrona)
    /// </summary>
    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var variableIds = request.Variables.Select(v => v.VariableId).ToList();
        if (variableIds.Distinct().Count() != variableIds.Count)
            throw new ArgumentException("Cada variável só pode ser informada uma vez.");

        // Só variáveis ativas podem ser usadas em novos chamados
        var variablesDb = (await _variableRepository.GetByIdListAsync(variableIds)).ToDictionary(v => v.Id);

        foreach (var variableId in variableIds)
        {
            if (!variablesDb.ContainsKey(variableId))
                throw new KeyNotFoundException($"Variável com ID '{variableId}' não encontrada.");
        }

        var totalWeight = variablesDb.Values.Sum(v => v.Weight);
        if (totalWeight > 1)
            throw new InvalidOperationException($"A soma dos pesos das variáveis ({totalWeight:0.00}) não pode ultrapassar 1.00.");

        request.Name = request.Name.Trim();
        request.Description = request.Description.Trim();

        var ticket = await _ticketRepository.CreateAsync(request);

        try
        {
            await _ticketVariableRepository.CreateBatchAsync(request.Variables.Select(tv => new CreateTicketVariableDto
            {
                TicketId = ticket.Id,
                VariableId = tv.VariableId,
                Value = tv.Value,
                Weight = variablesDb[tv.VariableId].Weight
            }).ToList());

            await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
            {
                TicketId = ticket.Id,
                StatusId = (int)StatusEnum.PendingPrioritization
            });
        }
        catch
        {
            // Rollback manual: remove o ticket (variáveis e logs saem em cascata)
            await _ticketRepository.DeleteAsync(ticket.Id);
            await _cache.InvalidateAsync();
            throw;
        }

        await _cache.InvalidateAsync();
        await _prioritizationQueue.EnqueueAsync(ticket.Id);

        return (await _ticketRepository.GetByIdAsync(ticket.Id))!;
    }

    /// <summary>
    /// Calcula a prioridade de um ticket pendente e muda o status para Open.
    /// Chamado pelo TicketPrioritizationHostedService.
    /// </summary>
    public async Task<TicketResponse> PrioritizeTicketAsync(Guid ticketId)
    {
        var ticket = await _ticketRepository.GetByIdAsync(ticketId)
            ?? throw new KeyNotFoundException($"Ticket com ID '{ticketId}' não encontrado.");

        // Já processado (ex.: item duplicado na fila)
        if (ticket.Status != StatusEnum.PendingPrioritization)
            return ticket;

        var (score, level) = await CalculateAsync(ticket.Variables);

        await _ticketRepository.UpdatePriorityAsync(ticketId, level, score, StatusEnum.Open);
        await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto { TicketId = ticketId, StatusId = (int)StatusEnum.Open });
        await _cache.InvalidateAsync();

        return (await _ticketRepository.GetByIdAsync(ticketId))!;
    }

    /// <summary>
    /// Obtém um ticket por ID. Usuários comuns só acessam os próprios chamados.
    /// </summary>
    public async Task<TicketResponse> GetByIdAsync(Guid id, CurrentUser currentUser)
    {
        // A regra de acesso roda sempre, inclusive quando o chamado vem do cache
        var ticket = await GetCachedAsync(id);
        EnsureCanView(ticket, currentUser);
        return ticket;
    }

    public async Task<PaginatedResponse<TicketResponse>> GetAllAsync(int page, int pageSize, TicketFilter filter)
    {
        ValidatePaging(page, pageSize);
        return (await _cache.GetOrCreateAsync(ListCacheKey("all", page, pageSize, filter),
            async () => await _ticketRepository.GetPagedAsync(page, pageSize, filter)))!;
    }

    public async Task<PaginatedResponse<TicketResponse>> GetByUserIdAsync(Guid userId, int page, int pageSize, TicketFilter filter)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId é obrigatório.", nameof(userId));

        ValidatePaging(page, pageSize);
        return (await _cache.GetOrCreateAsync(ListCacheKey($"user:{userId:N}", page, pageSize, filter),
            async () => await _ticketRepository.GetPagedAsync(page, pageSize, filter, userId)))!;
    }

    /// <summary>
    /// Atualiza o ticket e o atribui a quem fez a alteração.
    /// Regras: somente analista/admin; o criador não pode assumir o próprio chamado;
    /// um chamado já assumido por outro analista não pode ser transferido;
    /// chamados ainda em priorização ou já encerrados (Fechado, Cancelado) não podem ser alterados;
    /// voltar para "Aberto" devolve o chamado para a fila (sem analista responsável).
    /// </summary>
    public async Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request, CurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!currentUser.IsStaff)
            throw new ForbiddenAccessException("Somente analistas e administradores podem atualizar chamados.");

        if (!ManualStatuses.Contains(request.Status))
            throw new ArgumentException("Status inválido. Use Aberto, Em progresso, Resolvido, Fechado ou Cancelado.");

        var ticket = await GetExistingAsync(id);

        if (FinalStatuses.Contains(ticket.Status))
            throw new InvalidOperationException("Chamados fechados ou cancelados não podem mais ser alterados.");

        if (ticket.UserId == currentUser.Id)
            throw new ForbiddenAccessException("O criador do chamado não pode assumi-lo nem alterar seu status.");

        if (ticket.UserUpdatedId.HasValue && ticket.UserUpdatedId.Value != currentUser.Id)
            throw new ForbiddenAccessException("Este chamado já está atribuído a outro analista e não pode ser transferido.");

        if (ticket.Status == StatusEnum.PendingPrioritization)
            throw new InvalidOperationException("O chamado ainda está aguardando priorização. Tente novamente em instantes.");

        request.Id = id;
        request.UserId = currentUser.Id;
        request.Name = request.Name.Trim();
        request.Description = request.Description.Trim();

        // "Aberto" devolve o chamado para a fila: ninguém fica responsável e outro analista pode assumir
        Guid? responsible = request.Status == StatusEnum.Open ? null : currentUser.Id;
        await _ticketRepository.UpdateAsync(request, responsible);

        // Só registra log quando o status realmente muda (com quem fez a mudança)
        if (request.Status != ticket.Status)
        {
            await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
            {
                TicketId = id,
                StatusId = (int)request.Status,
                UserId = currentUser.Id
            });
        }

        // Invalida depois do log, para o histórico em cache não ficar sem a mudança
        await _cache.InvalidateAsync();
        return (await _ticketRepository.GetByIdAsync(id))!;
    }

    /// <summary>
    /// Recalcula a prioridade com os pesos atuais das variáveis (status Reprioritized).
    /// Não vale para chamados pendentes de priorização nem para finalizados (Resolvido, Fechado, Cancelado).
    /// </summary>
    public async Task<TicketResponse> ReprioritizeAsync(Guid ticketId, CurrentUser currentUser)
    {
        var ticket = await GetExistingAsync(ticketId);

        if (ticket.Status == StatusEnum.PendingPrioritization)
            throw new InvalidOperationException("O chamado ainda está aguardando a primeira priorização.");

        if (FinishedStatuses.Contains(ticket.Status))
            throw new InvalidOperationException("Chamados resolvidos, fechados ou cancelados não podem ser repriorizados.");

        if (ticket.Variables.Count == 0)
            throw new InvalidOperationException("Ticket sem variáveis não pode ser repriorizado.");

        var (score, level) = await CalculateAsync(ticket.Variables);

        await _ticketRepository.UpdatePriorityAsync(ticketId, level, score, StatusEnum.Reprioritized);

        if (ticket.Status != StatusEnum.Reprioritized)
        {
            await _ticketStatusLogRepository.CreateAsync(new CreateTicketStatusLogDto
            {
                TicketId = ticketId,
                StatusId = (int)StatusEnum.Reprioritized,
                UserId = currentUser.Id
            });
        }

        // Invalida depois do log, para o histórico em cache não ficar sem a mudança
        await _cache.InvalidateAsync();
        return (await _ticketRepository.GetByIdAsync(ticketId))!;
    }

    /// <summary>
    /// Histórico de status do chamado (quem fez cada mudança e quanto tempo durou cada status)
    /// </summary>
    public async Task<IEnumerable<TicketStatusLogResponse>> GetHistoryAsync(Guid ticketId, CurrentUser currentUser)
    {
        var ticket = await GetCachedAsync(ticketId);
        EnsureCanView(ticket, currentUser);
        return (await _cache.GetOrCreateAsync($"history:{ticketId:N}",
            async () => (await _ticketStatusLogRepository.GetByTicketIdAsync(ticketId)).ToList()))!;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await GetExistingAsync(id);
        var deleted = await _ticketRepository.DeleteAsync(id);
        await _cache.InvalidateAsync();
        return deleted;
    }

    /// <summary>
    /// Score = Σ(valor × peso). Usa o peso atual da variável; se ela foi excluída, usa o último peso aplicado.
    /// Quando o peso atual é diferente do aplicado, atualiza weight_applied para que o detalhe do chamado
    /// (nota × peso aplicado) continue somando exatamente o score.
    /// </summary>
    private async Task<(decimal Score, PriorityLevelEnum Level)> CalculateAsync(IReadOnlyCollection<TicketVariableResponse> ticketVariables)
    {
        var activeVariables = (await _variableRepository.GetByIdListAsync(ticketVariables.Select(v => v.VariableId)))
            .ToDictionary(v => v.Id);

        var applied = ticketVariables
            .Select(tv => (TicketVariable: tv,
                           Weight: activeVariables.TryGetValue(tv.VariableId, out var v) ? v.Weight : tv.WeightApplied))
            .ToList();

        var changedWeights = applied
            .Where(a => a.Weight != a.TicketVariable.WeightApplied)
            .Select(a => (a.TicketVariable.Id, a.Weight))
            .ToList();

        if (changedWeights.Count > 0)
            await _ticketVariableRepository.UpdateAppliedWeightsAsync(changedWeights);

        var score = _prioritizationService.CalculatePriorityScore(
            applied.Select(a => ((decimal)a.TicketVariable.Value, a.Weight)).ToList());

        return (score, _prioritizationService.GetPriorityLevel(score));
    }

    /// <summary>
    /// Chamado para leitura (detalhe/histórico), via cache. As gravações usam <see cref="GetExistingAsync"/>,
    /// que lê sempre do banco, para validar as regras com o estado atual.
    /// </summary>
    private async Task<TicketResponse> GetCachedAsync(Guid id)
        => await _cache.GetOrCreateAsync($"ticket:{id:N}", () => _ticketRepository.GetByIdAsync(id))
           ?? throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

    /// <summary>
    /// Chave da listagem: escopo (todos ou usuário) + página + filtros + busca
    /// </summary>
    private static string ListCacheKey(string scope, int page, int pageSize, TicketFilter filter)
        => $"list:{scope}:p{page}:s{pageSize}:st{(int?)filter.Status}:lv{(int?)filter.PriorityLevel}:q{Uri.EscapeDataString(filter.Search ?? string.Empty)}";

    private async Task<TicketResponse> GetExistingAsync(Guid id)
        => await _ticketRepository.GetByIdAsync(id)
           ?? throw new KeyNotFoundException($"Ticket com ID '{id}' não encontrado.");

    private static void EnsureCanView(TicketResponse ticket, CurrentUser currentUser)
    {
        if (!currentUser.IsStaff && ticket.UserId != currentUser.Id)
            throw new ForbiddenAccessException("Você não tem permissão para acessar este chamado.");
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1)
            throw new ArgumentException("Página deve ser maior que 0.", nameof(page));
        if (pageSize < 1 || pageSize > MaxPageSize)
            throw new ArgumentException($"PageSize deve estar entre 1 e {MaxPageSize}.", nameof(pageSize));
    }
}
