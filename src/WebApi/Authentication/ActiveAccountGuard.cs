using EquipFlow.Application.Ports;

namespace EquipFlow.WebApi.Authentication;

/// <summary>
/// Decides whether a token may still be used, given the account it was issued to.
/// </summary>
/// <remarks>
/// The login route refuses a deactivated account, but a token issued before the deletion stays
/// signed and valid until it expires, and the role claim in it says nothing about whether the account
/// still exists. So every request that arrives with a token is checked against the account behind it,
/// and a token for a deleted or missing account is refused from then on.
///
/// This is one read per authenticated request. That is the price of a deletion taking effect
/// immediately rather than at the next token expiry.
/// </remarks>
public static class ActiveAccountGuard
{
    /// <summary>
    /// True when <paramref name="subject"/> names an account that exists and is still in service.
    /// </summary>
    /// <param name="users">Accounts to look the subject up in.</param>
    /// <param name="subject">The subject claim from the token, which holds the account id.</param>
    /// <param name="cancellationToken">Cancellation token for the lookup.</param>
    public static async Task<bool> IsUsableAsync(
        IUserRepository users,
        string? subject,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
        {
            return false;
        }

        var account = await users.GetByIdAsync(userId, cancellationToken);
        return account is { IsActive: true };
    }
}
