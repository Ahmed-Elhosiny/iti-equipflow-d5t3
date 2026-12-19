using EquipFlow.Application.Search.Ports;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Turns a document code named in a question into the document it identifies, so that document's
/// passages can lead the answer.
/// </summary>
/// <remarks>
/// Only a code that identifies exactly one document counts. An equipment tag identifies a machine
/// and spans several documents (P-101 names five), so boosting on it would push the pump manual in
/// front of the lockout procedure for a question about isolating that pump. Measured against the
/// golden set, that boost breaks two cases that pass today, so the rule is the narrower one.
///
/// A code that resolves to nothing is not an error and is not a refusal: it is a token that looked
/// like a code and is not one, or a document the corpus does not hold, and retrieval answers as it
/// does without it.
/// </remarks>
public sealed class DocumentCodeResolver
{
    private readonly ICorpusDocumentCodeLookup _lookup;
    private readonly ILogger<DocumentCodeResolver>? _logger;

    public DocumentCodeResolver(
        ICorpusDocumentCodeLookup lookup,
        ILogger<DocumentCodeResolver>? logger = null)
    {
        _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
        _logger = logger;
    }

    /// <summary>
    /// Returns the documents named by a code in <paramref name="queryText"/>, in the order the
    /// question names them, or an empty list when it names none.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> ResolveAsync(
        string? queryText,
        CancellationToken cancellationToken = default)
    {
        var codes = DocumentCodeExtractor.Extract(queryText);
        if (codes.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var documents = new List<Guid>();
        try
        {
            foreach (var code in codes)
            {
                var matches = await _lookup.FindByCodeAsync(code, cancellationToken);
                if (matches.Count == 1 && !documents.Contains(matches[0]))
                {
                    documents.Add(matches[0]);
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Fail open, like the other pre-retrieval gates: a named document makes an answer
            // better, and a database hiccup must not make an answer impossible.
            _logger?.LogWarning(
                exception,
                "Named-document resolver could not read the corpus and let the question through without it.");
            return Array.Empty<Guid>();
        }

        return documents;
    }
}
