using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Queries;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Refuses a question that names a machine the corpus cannot answer for, before retrieval runs.
/// </summary>
/// <remarks>
/// The check reads the question, the corpus and the machine registry only. It never looks at a
/// relevance score, so a lower threshold cannot let another machine's manual through.
///
/// It distinguishes two situations that used to read the same. A tag nobody has registered is an
/// unknown machine: the question is about something this plant does not have. A tag that is
/// registered but has no documents is a known machine with a missing manual, and saying so is more
/// use to the person asking than telling them the equipment is unknown.
/// </remarks>
public sealed class CorpusScopeGate
{
    private readonly ICorpusTagLookup _tagLookup;
    private readonly IMachineRegistry? _registry;
    private readonly ILogger<CorpusScopeGate>? _logger;

    public CorpusScopeGate(
        ICorpusTagLookup tagLookup,
        IMachineRegistry? registry = null,
        ILogger<CorpusScopeGate>? logger = null)
    {
        _tagLookup = tagLookup ?? throw new ArgumentNullException(nameof(tagLookup));
        _registry = registry;
        _logger = logger;
    }

    /// <summary>
    /// Returns the refusal the question earns when it names a machine the corpus cannot answer for,
    /// or null when every named machine has documents or none is named.
    /// </summary>
    public async Task<ScopeRefusal?> FindAbsentEquipmentAsync(
        string? queryText,
        CancellationToken cancellationToken = default)
    {
        var tags = EquipmentTagExtractor.Extract(queryText);
        if (tags.Count == 0)
        {
            return null;
        }

        IReadOnlyCollection<string> known;
        try
        {
            known = await _tagLookup.FindKnownAsync(tags, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Fail open. The gate exists to stop a confident answer about a machine the corpus does
            // not cover; it is not a dependency retrieval should die on. If the corpus cannot be
            // read, the question goes through the normal path, which still has the groundedness
            // gate behind it. Refusing here would turn a database hiccup into a wrong refusal.
            // Logged, because a gate that is silently off is a gate nobody knows is off.
            _logger?.LogWarning(
                exception,
                "Absent-equipment gate could not read the corpus and let the question through unchecked.");
            return null;
        }

        var absent = tags.FirstOrDefault(tag => !known.Contains(tag));
        if (absent is null)
        {
            return null;
        }

        if (await IsRegisteredAsync(absent, cancellationToken))
        {
            return new ScopeRefusal(
                absent,
                RefusalKind.MachineWithoutDocuments,
                NoDocumentsYetReason(absent));
        }

        return new ScopeRefusal(absent, RefusalKind.AbsentEquipment, RefusalReason(absent));
    }

    private async Task<bool> IsRegisteredAsync(string tag, CancellationToken cancellationToken)
    {
        if (_registry is null)
        {
            return false;
        }

        try
        {
            var registered = await _registry.FindRegisteredAsync([tag], cancellationToken);
            return registered.Contains(tag);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A registry that cannot be read must not change a refusal that was already correct:
            // without it the question is refused as an unknown machine, which is what it was
            // before the registry existed.
            _logger?.LogWarning(exception, "The machine registry could not be read; refusing {Tag} as unknown.", tag);
            return false;
        }
    }

    /// <summary>
    /// The refusal a caller returns when the question names a machine the corpus does not cover.
    /// </summary>
    public static string RefusalReason(string tag) =>
        $"No document in the corpus covers equipment '{tag}'. The plant documents describe other machines, so this question is refused rather than answered from another machine's manual.";

    /// <summary>
    /// The refusal for a machine that is registered but has no documents yet.
    /// </summary>
    public static string NoDocumentsYetReason(string tag) =>
        $"'{tag}' is registered as a machine, but no documents have been uploaded for it yet. Add its manual and ask again.";
}

/// <summary>
/// Why a question was refused at the corpus gate.
/// </summary>
/// <param name="Tag">The machine the question named.</param>
/// <param name="Kind">Which of the two situations it is.</param>
/// <param name="Reason">The sentence the answer screen shows.</param>
public sealed record ScopeRefusal(string Tag, RefusalKind Kind, string Reason);
