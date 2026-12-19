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
/// Reads every account for the crew list.
/// </summary>
/// <remarks>
/// A read only. Accounts are created through <see cref="Commands.CreateUserCommand"/>; there is no
/// route here that edits, deactivates or deletes one, so a manager who can see the crew gains no
/// power over it.
/// </remarks>
public sealed class GetUsersQueryHandler(IUserRepository users)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserAccountDto>>
{
    public async Task<IReadOnlyList<UserAccountDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var accounts = await users.GetAllAsync(cancellationToken);

        return accounts
            .Select(account => new UserAccountDto(
                account.Id,
                account.Username,
                account.Role,
                account.IsActive))
            .ToList();
    }
}
