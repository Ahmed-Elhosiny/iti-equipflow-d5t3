using EquipFlow.Application.Ports;
using EquipFlow.Application.Users.Exceptions;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.Application.Users.Commands;

/// <summary>
/// Puts a deactivated account back into service, which is what makes deactivation safe to use.
/// </summary>
public sealed class ReactivateUserCommandHandler(IUserRepository users)
    : IRequestHandler<ReactivateUserCommand>
{
    public async Task Handle(ReactivateUserCommand command, CancellationToken cancellationToken)
    {
        if (!string.Equals(Roles.Canonical(command.ActorRole), Roles.Manager, StringComparison.Ordinal))
        {
            throw new UserDeletionNotAllowedException(
                Guid.Empty,
                command.TargetUserId,
                "Your role cannot reactivate an account.");
        }

        var target = await users.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new UserNotFoundException(command.TargetUserId);

        if (target.IsActive)
        {
            return;
        }

        target.Reactivate();
        await users.UpdateAsync(target, cancellationToken);
    }
}
