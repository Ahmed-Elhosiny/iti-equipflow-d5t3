using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Removes an account outright, which is only allowed when nothing points at it.
/// </summary>
/// <param name="TargetUserId">The account to remove.</param>
/// <param name="ActorId">The manager asking for it.</param>
/// <param name="ActorRole">The role the manager is signed in with.</param>
public sealed record DeleteUserCommand(Guid TargetUserId, Guid ActorId, string ActorRole) : IRequest;
