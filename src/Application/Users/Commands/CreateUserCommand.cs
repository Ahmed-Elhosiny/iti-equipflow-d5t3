using MediatR;

namespace EquipFlow.Application.Users.Commands;

public record CreateUserCommand(
    string Username,
    string Password,
    string Role,
    string CreatedByUserId) : IRequest<CreateUserResult>;

/// <summary>
/// The account as the caller may see it. The password and its hash never leave the handler.
/// </summary>
public sealed record CreateUserResult(Guid Id, string Username, string Role);
