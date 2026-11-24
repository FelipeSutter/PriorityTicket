namespace PriorityTicket.Domain.Exceptions;

/// <summary>
/// Lançada quando o usuário autenticado não tem permissão para executar a ação (HTTP 403).
/// </summary>
public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message) : base(message)
    {
    }
}
