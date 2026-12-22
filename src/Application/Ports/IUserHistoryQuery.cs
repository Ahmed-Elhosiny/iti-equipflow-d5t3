namespace EquipFlow.Application.Ports;

/// <summary>
/// Everything an account is named on, counted, so a hard delete can be refused when anything at all
/// points at the account.
/// </summary>
/// <remarks>
/// The ids are plain strings and Guids with no foreign keys, deliberately: history is meant to
/// outlive an account. That means nothing in the database stops a hard delete, so the rule lives
/// here, and it is stated with the counts so the person clicking knows what they would lose.
/// </remarks>
/// <param name="WorkOrdersRaised">Work orders the account created.</param>
/// <param name="WorkOrdersDecided">Work orders the account approved, rejected or cancelled.</param>
/// <param name="ApprovalActions">Audit rows recorded against the account.</param>
/// <param name="Runs">Agent runs the account paid for.</param>
/// <param name="Conversations">Conversations the account started.</param>
/// <param name="MachinesRegistered">Machines the account added to the registry.</param>
/// <param name="AccountsCreated">Logins the account created.</param>
public sealed record UserHistory(
    int WorkOrdersRaised,
    int WorkOrdersDecided,
    int ApprovalActions,
    int Runs,
    int Conversations,
    int MachinesRegistered,
    int AccountsCreated)
{
    /// <summary>Gets the counts for an account nothing points at.</summary>
    public static UserHistory None { get; } = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>Gets the total number of rows that point at the account.</summary>
    public int Total =>
        WorkOrdersRaised + WorkOrdersDecided + ApprovalActions + Runs + Conversations +
        MachinesRegistered + AccountsCreated;

    /// <summary>
    /// Gets the counts as one readable sentence, naming only what is not zero.
    /// </summary>
    public string Describe()
    {
        var parts = new List<string>();
        Add(parts, WorkOrdersRaised, "work order", "raised");
        Add(parts, WorkOrdersDecided, "decision", "on work orders");
        Add(parts, ApprovalActions, "audit row", "recorded");
        Add(parts, Runs, "agent run", "paid for");
        Add(parts, Conversations, "conversation", "started");
        Add(parts, MachinesRegistered, "machine", "registered");
        Add(parts, AccountsCreated, "login", "created");
        return string.Join(", ", parts);
    }

    private static void Add(List<string> parts, int count, string noun, string verb)
    {
        if (count <= 0)
        {
            return;
        }

        parts.Add($"{count} {noun}{(count == 1 ? string.Empty : "s")} {verb}");
    }
}

/// <summary>
/// Counts what an account is named on, so the delete rule can be applied before anything is removed.
/// </summary>
public interface IUserHistoryQuery
{
    /// <summary>
    /// Counts every row that points at the account.
    /// </summary>
    /// <param name="userId">The account to look up.</param>
    /// <param name="ct">Cancellation token for the lookup.</param>
    Task<UserHistory> CountAsync(Guid userId, CancellationToken ct);

    /// <summary>
    /// Counts every row that points at any of these accounts, for a whole crew list in one pass.
    /// </summary>
    /// <remarks>
    /// Seven grouped queries in total, not seven per account: the crew list is read on every visit
    /// to the accounts screen, and a per-account loop would make that screen N+1.
    /// </remarks>
    /// <param name="userIds">The accounts to count for.</param>
    /// <param name="ct">Cancellation token for the lookup.</param>
    /// <returns>One entry per account asked for, zeroed where nothing points at it.</returns>
    Task<IReadOnlyDictionary<Guid, UserHistory>> CountAllAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken ct);
}
