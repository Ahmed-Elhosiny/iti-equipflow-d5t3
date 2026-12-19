namespace EquipFlow.Application.Options;

public sealed class CostGovernorOptions
{
    public const string SectionName = "CostGovernor";

    /// <summary>
    /// The token allowance a month is expected to cover, used for reporting and for the pre-flight
    /// estimate. It is not what a user's budget is sized from: see <see cref="DefaultMonthlyBudgetUsd"/>.
    /// </summary>
    public int DefaultMonthlyTokenBudget { get; set; } = 100000;

    /// <summary>
    /// The monthly allowance seeded for each user, in dollars.
    /// </summary>
    /// <remarks>
    /// A dollar figure, deliberately. The allowance used to be derived from
    /// <see cref="DefaultMonthlyTokenBudget"/> at a flat $1.00 per 1,000 tokens, roughly 6,700 times
    /// the rate the ledger charges, so the seeded allowance came out at $100 and no user could ever
    /// spend it. The ledger is the only place tokens become dollars. At the measured cost of one ask
    /// (about $0.00024 at the published gpt-4o-mini rates) $5 is roughly 20,000 asks a month, which
    /// is heavy use for one technician and a limit a manager can lower to demonstrate the refusal.
    /// </remarks>
    public decimal DefaultMonthlyBudgetUsd { get; set; } = 5.00m;

    public bool HardCutOff { get; set; } = true;
    
    public decimal SafetyMargin { get; set; } = 1.2m;
}
