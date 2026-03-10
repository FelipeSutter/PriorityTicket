using PriorityTicket.Domain.Bases;

namespace PriorityTicket.Domain.DTOs;

/// <summary>
/// DTO para atualizar um usuário
/// </summary>
public class UpdateUserRequest : UserBase
{
    public Guid Id { get; set; }
}