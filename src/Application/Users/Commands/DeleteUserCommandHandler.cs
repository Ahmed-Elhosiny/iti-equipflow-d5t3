using EquipFlow.Application.Ports;
using EquipFlow.Application.Users.Exceptions;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Deletes an account outright, and only when it is empty of history.
/// </summary>
/// <remarks>
/// Deleting is the exceptional action: the default is <see cref="DeactivateUserCommand"/>, which
/// keeps the row so the work stays attributed. This handler is what enforces that split, because
/// nothing in the database does. The ids that name an account are strings and plain Guids with no
/// foreign keys, so a delete would succeed silently and leave work orders, approvals, runs and spend
/// rows pointing at nobody.
/// </remarks>
public sealed class DeleteUserCommandHandler(IUserRepository users, IUserHistoryQuery history)
    : IRequestHandler<DeleteUserCommand>
{
    public async Task Handle(DeleteUserCommand command, CancellationToken cancellationToken)
    {
        if (!string.Equals(Roles.Canonical(command.ActorRole), Roles.Manager, StringComparison.Ordinal))
        {
            throw new UserDeletionNotAllowedException(
                command.ActorId,
                command.TargetUserId,
                "Your role cannot delete an account.");
        }

        var target = await users.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new UserNotFoundException(command.TargetUserId);

        if (target.Id == command.ActorId)
        {
            throw new UserDeletionNotAllowedException(
                command.ActorId,
                target.Id,
                "You cannot delete your own account.");
        }

        var attached = await history.CountAsync(target.Id, cancellationToken);
        if (attached.Total > 0)
        {
            throw new UserHasHistoryException(target.Id, target.Username, attached);
        }

        await users.RemoveAsync(target, cancellationToken);
    }
}
