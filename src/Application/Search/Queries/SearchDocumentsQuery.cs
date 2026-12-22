using EquipFlow.Domain.Search;
using MediatR;

namespace EquipFlow.Application.Search.Queries;

public sealed record SearchDocumentsQuery(
    string QueryText,
    int TopK = 10,
    SearchFilters? Filters = null) : IRequest<SearchDocumentsQueryResult>;

/// <summary>
/// Why retrieval produced no passages. Callers need the difference: a follow-up question may be
/// retried with the previous question's words when nothing scored high enough, but a question that
/// is outside the corpus must not be rescued that way, or the previous question's words become the
/// evidence for this one.
/// </summary>
public enum RefusalKind
{
    None = 0,
    NoRelevantPassages = 1,
    AbsentEquipment = 2,
    OutOfCorpus = 3,

    /// <summary>
    /// The question names a machine that is registered, but no document has been uploaded for it
    /// yet. A different situation from <see cref="AbsentEquipment"/>, and a different next step:
    /// the machine is known, its manual is missing.
    /// </summary>
    MachineWithoutDocuments = 4
}

public sealed record SearchDocumentsQueryResult(
    IReadOnlyList<SearchResult> Results,
    bool IsRefusal,
    string? RefusalReason,
    RefusalKind Kind = RefusalKind.None)
{
    public static SearchDocumentsQueryResult Success(IReadOnlyList<SearchResult> results) =>
        new(results, false, null);

    public static SearchDocumentsQueryResult Refused(
        string reason,
        RefusalKind kind = RefusalKind.NoRelevantPassages) =>
        new(Array.Empty<SearchResult>(), true, reason, kind);
}
