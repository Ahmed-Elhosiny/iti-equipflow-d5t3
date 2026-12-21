using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Deletes an account, which in this application means deactivating it.
/// </summary>
/// <param name="TargetUserId">The account to delete.</param>
/// <param name="ActorId">The signed-in account asking for the deletion.</param>
/// <param name="ActorRole">The role the caller holds, as issued in their token.</param>
public sealed record DeactivateUserCommand(Guid TargetUserId, Guid ActorId, string ActorRole)
    : IRequest<DeactivateUserResult>;

/// <summary>
/// The account after the deletion, as the caller may see it. There is no password and no hash.
/// </summary>
public sealed record DeactivateUserResult(Guid Id, string Username, string Role, bool IsActive);
