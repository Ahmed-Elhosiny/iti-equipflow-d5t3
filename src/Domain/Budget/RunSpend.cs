using EquipFlow.Domain.Budget.ValueObjects;

namespace EquipFlow.Domain.Budget;

public class RunSpend
{
    public Guid Id { get; private set; }
    public Guid RunId { get; private set; }

    /// <summary>
    /// The agent run this spend belongs to, so the run log and the receipt can be joined.
    /// Null on rows written before the column existed, and on spend that no agent run produced.
    /// </summary>
    public Guid? AgentRunId { get; private set; }
    public Guid UserId { get; private set; }
    public Money ReservedAmount { get; private set; }
    public Money ActualAmount { get; private set; }
    public string ModelUsed { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public RunSpend(Guid runId, Guid userId, Money reservedAmount, Money actualAmount, string modelUsed, Guid? agentRunId = null)
    {
        Id = Guid.NewGuid();
        RunId = runId;
        UserId = userId;
        ReservedAmount = reservedAmount;
        ActualAmount = actualAmount;
        ModelUsed = modelUsed;
        AgentRunId = agentRunId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}