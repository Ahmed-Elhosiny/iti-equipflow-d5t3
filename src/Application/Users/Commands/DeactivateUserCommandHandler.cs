using EquipFlow.Application.Ports;
using EquipFlow.Application.Users.Exceptions;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Deactivates an account, after deciding whether the caller is allowed to delete it.
/// </summary>
/// <remarks>
/// Deleting is deactivating. Nothing is removed, so the documents a person ingested, the work orders
/// they opened and the spend they were charged stay attributed to their id and every citation and
/// audit row still resolves.
///
/// Who may delete whom is decided here, not only on the route, for the same reason the budget review
/// guard is here: the route can say "Manager or Supervisor" but it cannot say that a Supervisor may
/// not delete a Manager, and it cannot stop a Manager deleting their own account.
/// </remarks>
public sealed class DeactivateUserCommandHandler(IUserRepository users)
    : IRequestHandler<DeactivateUserCommand, DeactivateUserResult>
{
    public async Task<DeactivateUserResult> Handle(
        DeactivateUserCommand command,
        CancellationToken cancellationToken)
    {
        var target = await users.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new UserNotFoundException(command.TargetUserId);

        // Nobody deletes themselves, whatever their role. A Manager who wants out asks another one.
        if (target.Id == command.ActorId)
        {
            throw new UserDeletionNotAllowedException(
                command.ActorId,
                target.Id,
                "You cannot delete your own account.");
        }

        var actorRole = Roles.Canonical(command.ActorRole);
        var targetRole = Roles.Canonical(target.Role);

        var allowed = actorRole switch
        {
            // A Manager may delete anyone but themselves, and the self case is already refused above.
            Roles.Manager => true,

            // A Supervisor may delete the two roles below them and nobody else: not a Manager, and
            // not another Supervisor.
            Roles.Supervisor => targetRole is Roles.Engineer or Roles.Technician,

            _ => false
        };

        if (!allowed)
        {
            throw new UserDeletionNotAllowedException(
                command.ActorId,
                target.Id,
                "Your role cannot delete that account.");
        }

        // Already deactivated: the caller asked for a state the account is already in, so this is the
        // same outcome and there is nothing to write a second time.
        if (!target.IsActive)
        {
            return new DeactivateUserResult(target.Id, target.Username, target.Role, target.IsActive);
        }

        target.Deactivate();
        await users.UpdateAsync(target, cancellationToken);

        return new DeactivateUserResult(target.Id, target.Username, target.Role, target.IsActive);
    }
}
