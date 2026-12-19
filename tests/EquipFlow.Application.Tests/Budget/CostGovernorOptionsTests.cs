using EquipFlow.Application.Options;

namespace EquipFlow.Application.Tests.Budget;

/// <summary>
/// The seeded allowance is a dollar figure, and it is small enough to be a real limit. It used to be
/// derived from the token budget at a flat $1.00 per 1,000 tokens, about 6,700 times the rate the
/// ledger charges, which produced a $100 allowance nobody could spend.
/// </summary>
public sealed class CostGovernorOptionsTests
{
    [Fact]
    public void DefaultMonthlyBudgetUsd_IsFiveDollars()
    {
        var options = new CostGovernorOptions();

        Assert.Equal(5.00m, options.DefaultMonthlyBudgetUsd);
    }

    [Fact]
    public void TheSeededAllowance_IsNotDerivedFromTheTokenBudget()
    {
        // At the ledger's rate ($0.15 per million prompt tokens) 100,000 tokens is about $0.02, not
        // $5. If these two ever have to agree again, it is the ledger that converts, not the seeder.
        var options = new CostGovernorOptions();
        var ledgerRateForTheTokenBudget = options.DefaultMonthlyTokenBudget / 1000m * 0.00015m;

        Assert.NotEqual(ledgerRateForTheTokenBudget, options.DefaultMonthlyBudgetUsd);
        Assert.True(options.DefaultMonthlyBudgetUsd > ledgerRateForTheTokenBudget);
    }
}
