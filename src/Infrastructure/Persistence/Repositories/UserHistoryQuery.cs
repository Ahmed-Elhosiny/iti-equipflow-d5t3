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
}
