using System.Text;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Infrastructure.Persistence;

/// <summary>
/// One plant document from the seed corpus, ready to be chunked and embedded.
/// </summary>
/// <param name="Title">Document title, shown in the citation.</param>
/// <param name="Type">Document type, must be a valid <see cref="DocumentType"/> value.</param>
/// <param name="EquipmentId">Equipment tag this document is filed under, or null for plant-wide documents.</param>
/// <param name="ProductionLine">Production line this document belongs to, or null for plant-wide documents.</param>
/// <param name="Version">Document revision, e.g. "3.2".</param>
/// <param name="Source">Document library the file came from.</param>
/// <param name="Format">Source file format.</param>
/// <param name="Body">Markdown body with no front matter.</param>
public sealed record SeedDocument(
    string Title,
    DocumentType Type,
    string? EquipmentId,
    string? ProductionLine,
    string Version,
    string Source,
    string Format,
    string Body);

/// <summary>
/// Loads the seed corpus from the markdown files embedded in this assembly.
/// </summary>
/// <remarks>
/// Each file carries its own metadata in a leading front-matter block, so adding a document
/// is a matter of dropping a .md file into Persistence/SeedData. The project file embeds
/// every .md file in that folder as an EmbeddedResource.
/// </remarks>
public static class SeedDocumentLoader
{
    private const string ResourcePrefix = "EquipFlow.Infrastructure.Persistence.SeedData.";

    private static readonly Lazy<IReadOnlyList<SeedDocument>> Corpus = new(LoadCorpus);

    /// <summary>
    /// Gets the seed corpus, loaded once per process.
    /// </summary>
    public static IReadOnlyList<SeedDocument> Load() => Corpus.Value;

    private static IReadOnlyList<SeedDocument> LoadCorpus()
    {
        var assembly = typeof(SeedDocumentLoader).Assembly;

        var resourceNames = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                           && name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        if (resourceNames.Count == 0)
        {
            throw new InvalidOperationException(
                $"No seed documents were found. Expected embedded resources named '{ResourcePrefix}*.md'. " +
                "Check that the files live in src/Infrastructure/Persistence/SeedData and that " +
                "EquipFlow.Infrastructure.csproj embeds Persistence\\SeedData\\*.md as EmbeddedResource.");
        }

        var documents = new List<SeedDocument>(resourceNames.Count);
        foreach (var resourceName in resourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded seed resource '{resourceName}' could not be opened.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            documents.Add(Parse(resourceName, reader.ReadToEnd()));
        }

        return documents;
    }

    private static SeedDocument Parse(string resourceName, string raw)
    {
        var text = raw.Replace("\r\n", "\n", StringComparison.Ordinal);
        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var body = text;

        if (text.StartsWith("---\n", StringComparison.Ordinal))
        {
            var closingIndex = text.IndexOf("\n---", 3, StringComparison.Ordinal);
            if (closingIndex < 0)
            {
                throw new InvalidOperationException(
                    $"Seed document '{resourceName}' opens a front-matter block but never closes it with '---'.");
            }

            foreach (var line in text[4..closingIndex].Split('\n'))
            {
                var separator = line.IndexOf(':');
                if (separator <= 0)
                {
                    continue;
                }

                var key = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim();
                if (key.Length > 0)
                {
                    metadata[key] = value;
                }
            }

            var bodyStart = text.IndexOf('\n', closingIndex + 4);
            body = bodyStart >= 0 ? text[(bodyStart + 1)..] : string.Empty;
        }

        var title = Require(metadata, "title", resourceName);

        var typeText = Require(metadata, "type", resourceName);
        if (!Enum.TryParse<DocumentType>(typeText, ignoreCase: true, out var type))
        {
            throw new InvalidOperationException(
                $"Seed document '{resourceName}' has type '{typeText}', which is not a valid DocumentType. " +
                $"Valid values: {string.Join(", ", Enum.GetNames<DocumentType>())}.");
        }

        body = body.Trim();
        if (body.Length == 0)
        {
            throw new InvalidOperationException($"Seed document '{resourceName}' has an empty body.");
        }

        return new SeedDocument(
            title,
            type,
            NullIfBlank(metadata.GetValueOrDefault("equipment")),
            NullIfBlank(metadata.GetValueOrDefault("line")),
            metadata.GetValueOrDefault("version", "1.0"),
            metadata.GetValueOrDefault("source", "EquipTech Plant Documentation Library"),
            metadata.GetValueOrDefault("format", "PDF"),
            body);
    }

    private static string Require(IReadOnlyDictionary<string, string> metadata, string key, string resourceName)
    {
        var value = metadata.GetValueOrDefault(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Seed document '{resourceName}' is missing the required front-matter key '{key}'.");
        }

        return value.Trim();
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
