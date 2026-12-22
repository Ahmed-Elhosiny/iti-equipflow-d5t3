using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Puts a deactivated account back into service.
/// </summary>
/// <param name="TargetUserId">The account to bring back.</param>
/// <param name="ActorRole">The role the caller is signed in with.</param>
public sealed record ReactivateUserCommand(Guid TargetUserId, string ActorRole) : IRequest;
