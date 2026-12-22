using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Users.Queries;

/// <summary>
/// Lists the accounts a manager or supervisor can see: who they are and what they may do.
/// </summary>
public sealed record GetUsersQuery : IRequest<IReadOnlyList<UserAccountDto>>;

/// <summary>
/// An account as the crew list shows it: identity, role, whether it can sign in, and whether
/// anything at all points at it.
/// </summary>
/// <param name="Id">Identifier of the account.</param>
/// <param name="Username">Username exactly as it was stored.</param>
/// <param name="Role">Role the account holds.</param>
/// <param name="IsActive">Whether the account can sign in.</param>
/// <param name="AttachedCount">How many rows name the account; zero means it can be deleted.</param>
/// <param name="CanBeDeleted">Whether a hard delete would be allowed right now.</param>
public sealed record UserAccountDto(
    Guid Id,
    string Username,
    string Role,
    bool IsActive,
    int AttachedCount,
    bool CanBeDeleted);

/// <summary>
/// Reads the crew list: every login, in service or not.
/// </summary>
/// <remarks>
/// Deactivated accounts stay on the list, marked inactive, so the manager can see who is out and
/// bring them back. Each row carries the count of rows that name the account, so the screen can
/// close the delete button and say why before anyone clicks, rather than learning it from a 409.
/// The counts come from one batched lookup, not one per row.
/// </remarks>
public sealed class GetUsersQueryHandler(IUserRepository users, IUserHistoryQuery history)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserAccountDto>>
{
    public async Task<IReadOnlyList<UserAccountDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var accounts = await users.GetAllAsync(cancellationToken);
        var counts = await history.CountAllAsync(
            accounts.Select(account => account.Id).ToList(),
            cancellationToken);

        // Deactivated accounts stay on the list, marked inactive: the manager needs to see who is
        // out of service and to be able to bring them back.
        return accounts
            .OrderByDescending(account => account.IsActive)
            .ThenBy(account => account.Username, StringComparer.OrdinalIgnoreCase)
            .Select(account =>
            {
                var attached = counts.TryGetValue(account.Id, out var counted) ? counted.Total : 0;
                return new UserAccountDto(
                    account.Id,
                    account.Username,
                    account.Role,
                    account.IsActive,
                    attached,
                    attached == 0);
            })
            .ToList();
    }
}
