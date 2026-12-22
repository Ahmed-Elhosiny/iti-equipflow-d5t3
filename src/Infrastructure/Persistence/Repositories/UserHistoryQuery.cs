using EquipFlow.Application.Ports;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

/// <summary>
/// Counts the rows that name an account, so a hard delete can be refused rather than orphaning them.
/// </summary>
/// <remarks>
/// Every count is one query against the table that carries the id. The account id travels as a
/// string on work orders, approval actions and the machine registry, and as a Guid on budgets, spend
/// and conversations, so each side is compared in its own shape.
/// </remarks>
public sealed class UserHistoryQuery(EquipFlowDbContext context) : IUserHistoryQuery
{
    public async Task<UserHistory> CountAsync(Guid userId, CancellationToken ct)
    {
        var id = userId.ToString();

        var workOrdersRaised = await context.WorkOrders.CountAsync(order => order.CreatedBy == id, ct);
        var workOrdersDecided = await context.WorkOrders.CountAsync(order => order.DecisionBy == id, ct);
        var approvalActions = await context.ApprovalActions.CountAsync(action => action.ActorUserId == id, ct);
        var runs = await context.RunSpends.CountAsync(spend => spend.UserId == userId, ct);
        var conversations = await context.Conversations.CountAsync(conversation => conversation.UserId == id, ct);
        var machinesRegistered = await context.Equipments.CountAsync(machine => machine.RegisteredByUserId == id, ct);
        var accountsCreated = await context.Users.CountAsync(account => account.CreatedByUserId == id, ct);

        return new UserHistory(
            workOrdersRaised,
            workOrdersDecided,
            approvalActions,
            runs,
            conversations,
            machinesRegistered,
            accountsCreated);
    }

    public async Task<IReadOnlyDictionary<Guid, UserHistory>> CountAllAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken ct)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, UserHistory>();
        }

        var ids = userIds.Select(id => id.ToString()).ToHashSet();

        // One query per table, grouped by the id that names the account. Everything is then
        // assembled in memory, so the crew list costs seven queries however long it gets.
        var raised = await context.WorkOrders
            .Where(order => ids.Contains(order.CreatedBy))
            .GroupBy(order => order.CreatedBy)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var decided = await context.WorkOrders
            .Where(order => order.DecisionBy != null && ids.Contains(order.DecisionBy))
            .GroupBy(order => order.DecisionBy!)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var approvals = await context.ApprovalActions
            .Where(action => ids.Contains(action.ActorUserId))
            .GroupBy(action => action.ActorUserId)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var runs = await context.RunSpends
            .Where(spend => userIds.Contains(spend.UserId))
            .GroupBy(spend => spend.UserId)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var conversations = await context.Conversations
            .Where(conversation => ids.Contains(conversation.UserId))
            .GroupBy(conversation => conversation.UserId)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var machines = await context.Equipments
            .Where(machine => ids.Contains(machine.RegisteredByUserId))
            .GroupBy(machine => machine.RegisteredByUserId)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var created = await context.Users
            .Where(account => account.CreatedByUserId != null && ids.Contains(account.CreatedByUserId))
            .GroupBy(account => account.CreatedByUserId!)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Id, row => row.Count, ct);

        var result = new Dictionary<Guid, UserHistory>();
        foreach (var userId in userIds)
        {
            var id = userId.ToString();
            result[userId] = new UserHistory(
                raised.GetValueOrDefault(id),
                decided.GetValueOrDefault(id),
                approvals.GetValueOrDefault(id),
                runs.GetValueOrDefault(userId),
                conversations.GetValueOrDefault(id),
                machines.GetValueOrDefault(id),
                created.GetValueOrDefault(id));
        }

        return result;
    }
}
