using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Users.Queries;

/// <summary>
/// Lists the accounts a manager or supervisor can see: who they are and what they may do.
/// </summary>
public sealed record GetUsersQuery : IRequest<IReadOnlyList<UserAccountDto>>;

/// <summary>
/// An account as the crew list shows it: identity, role and whether it can sign in.
/// </summary>
/// <param name="Id">Identifier of the account.</param>
/// <param name="Username">Username exactly as it was stored.</param>
/// <param name="Role">Role the account holds.</param>
/// <param name="IsActive">Whether the account can sign in.</param>
public sealed record UserAccountDto(Guid Id, string Username, string Role, bool IsActive);

/// <summary>
/// Reads the crew list: every account that is still in service.
/// </summary>
/// <remarks>
/// A deleted account is deactivated, and a deactivated account leaves this list. It is not shown
/// greyed out and there is no switch to bring it back into view: the crew list is the people who can
/// sign in, and a deleted account cannot. The records it left behind keep its id and are unaffected.
/// </remarks>
public sealed class GetUsersQueryHandler(IUserRepository users)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserAccountDto>>
{
    public async Task<IReadOnlyList<UserAccountDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var accounts = await users.GetAllAsync(cancellationToken);

        // Deactivated accounts stay on the list, marked inactive: the manager needs to see who is
        // out of service and to be able to bring them back.
        return accounts
            .OrderByDescending(account => account.IsActive)
            .ThenBy(account => account.Username, StringComparer.OrdinalIgnoreCase)
            .Select(account => new UserAccountDto(
                account.Id,
                account.Username,
                account.Role,
                account.IsActive))
            .ToList();
    }
}
