using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;

namespace EquipFlow.Application.WorkOrders.Queries;

/// <summary>
/// Puts a person's name and role on the rows they raised.
/// </summary>
/// <remarks>
/// A work order stores its creator as a bare user id, and the screen used to print a made-up name
/// for anyone who was not the reader. Names are resolved here, in one lookup per page, so a row
/// shows the account that raised it, and a null name means the id no longer resolves to an account:
/// a deleted login. The screen must say so rather than invent somebody.
///
/// The role travels with the name because approval is routed by the raiser's role: an order an
/// Engineer raised waits on a Supervisor, everything else waits on an Engineer. The screen applies
/// the same rule to decide whether to offer the decision at all, so it needs the role, not just a name.
/// </remarks>
internal static class CreatorNames
{
    public sealed record Account(string Username, string Role);

    public static async Task<IReadOnlyDictionary<Guid, Account>> ResolveAsync(
        IUserRepository users,
        IEnumerable<WorkOrder> workOrders,
        CancellationToken cancellationToken)
    {
        // The raisers and the people who decided, in one lookup: a decision history prints a name
        // next to every entry, and the actor is stored as a bare user id just like the raiser.
        var ids = workOrders
            .SelectMany(workOrder => workOrder.ApprovalActions
                .Select(action => action.ActorUserId)
                .Concat(workOrder.SafetyPrerequisites
                    .Select(step => step.CompletedBy)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Select(id => id!))
                .Append(workOrder.CreatedBy))
            .Select(id => Guid.TryParse(id, out var parsed) ? parsed : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<Guid, Account>();
        }

        var usernames = await users.GetUsernamesAsync(ids, cancellationToken);
        var roles = await users.GetRolesAsync(ids, cancellationToken);

        return ids.ToDictionary(
            id => id,
            id => new Account(
                usernames.TryGetValue(id, out var username) ? username : string.Empty,
                roles.TryGetValue(id, out var role) ? role : string.Empty));
    }

    public static Account? Find(IReadOnlyDictionary<Guid, Account> accounts, string createdBy) =>
        Guid.TryParse(createdBy, out var id) && accounts.TryGetValue(id, out var account) ? account : null;

    public static string? NameOf(IReadOnlyDictionary<Guid, Account> accounts, string createdBy) =>
        Find(accounts, createdBy) is { Username.Length: > 0 } account ? account.Username : null;

    public static string? RoleOf(IReadOnlyDictionary<Guid, Account> accounts, string createdBy) =>
        Find(accounts, createdBy) is { Role.Length: > 0 } account ? account.Role : null;
}
