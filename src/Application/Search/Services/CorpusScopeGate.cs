using EquipFlow.Application.Search.Ports;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Refuses a question that names a machine the corpus has no document for, before retrieval runs.
/// </summary>
/// <remarks>
/// The check reads the question and the corpus only. It never looks at a relevance score, so a
/// lower threshold cannot let another machine's manual through: the question names K-501, no
/// document mentions K-501, and the answer is a refusal instead of the nearest pump's torque table.
/// </remarks>
public sealed class CorpusScopeGate
{
    private readonly ICorpusTagLookup _tagLookup;
    private readonly ILogger<CorpusScopeGate>? _logger;

    public CorpusScopeGate(ICorpusTagLookup tagLookup, ILogger<CorpusScopeGate>? logger = null)
    {
        _tagLookup = tagLookup ?? throw new ArgumentNullException(nameof(tagLookup));
        _logger = logger;
    }

    /// <summary>
    /// Returns the first equipment tag named in <paramref name="queryText"/> that the corpus does
    /// not mention, or null when every named machine is in the corpus or none is named.
    /// </summary>
    public async Task<string?> FindAbsentEquipmentAsync(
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

        return tags.FirstOrDefault(tag => !known.Contains(tag));
    }

    /// <summary>
    /// The refusal a caller returns when the question names a machine the corpus does not cover.
    /// </summary>
    public static string RefusalReason(string tag) =>
        $"No document in the corpus covers equipment '{tag}'. The plant documents describe other machines, so this question is refused rather than answered from another machine's manual.";
}
