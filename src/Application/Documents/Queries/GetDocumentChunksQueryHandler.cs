using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Documents.Queries;

/// <summary>
/// Lists a document's chunks in reading order.
/// </summary>
/// <remarks>
/// Page first, because pages are what a citation names. Within a page there is no stored position,
/// so the section's own number orders it: "2. Tools" before "10. Post-installation checks", which a
/// plain string sort gets backwards. A chunk with no section number sorts after the numbered ones on
/// the same page, and the chunk id breaks the remaining ties so two reads never disagree.
/// </remarks>
public sealed class GetDocumentChunksQueryHandler(
    IDocumentRepository documents,
    IDocumentChunkRepository chunks)
    : IRequestHandler<GetDocumentChunksQuery, IReadOnlyList<DocumentChunkDto>?>
{
    public async Task<IReadOnlyList<DocumentChunkDto>?> Handle(
        GetDocumentChunksQuery request,
        CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(request.DocumentId, cancellationToken);
        if (document is null)
        {
            return null;
        }

        var stored = await chunks.GetByDocumentIdAsync(request.DocumentId, cancellationToken);

        return stored
            .OrderBy(chunk => chunk.Metadata.PageNumber ?? int.MaxValue)
            .ThenBy(chunk => SectionOrder.Parse(chunk.Metadata.Section))
            .ThenBy(chunk => chunk.Id)
            .Select(chunk => new DocumentChunkDto(
                chunk.Id,
                chunk.Metadata.Section,
                chunk.Metadata.PageNumber,
                chunk.Content))
            .ToList();
    }
}

/// <summary>
/// A section label's own ordering, so "2." comes before "10." and a decimal section sorts under its
/// parent.
/// </summary>
public readonly record struct SectionOrder(bool IsNumbered, int Major, int Minor, string Label)
    : IComparable<SectionOrder>
{
    /// <summary>Reads the leading number out of a section label.</summary>
    /// <param name="section">The stored section label.</param>
    /// <returns>The label's ordering.</returns>
    public static SectionOrder Parse(string? section)
    {
        var label = (section ?? string.Empty).Trim();
        if (label.Length == 0)
        {
            return new SectionOrder(false, 0, 0, label);
        }

        var end = 0;
        while (end < label.Length && char.IsDigit(label[end]))
        {
            end++;
        }

        if (end == 0 || !int.TryParse(label[..end], out var major))
        {
            return new SectionOrder(false, 0, 0, label);
        }

        var minor = 0;
        var afterDot = end < label.Length && label[end] == '.' ? end + 1 : -1;
        if (afterDot > 0)
        {
            var minorEnd = afterDot;
            while (minorEnd < label.Length && char.IsDigit(label[minorEnd]))
            {
                minorEnd++;
            }

            if (minorEnd > afterDot && int.TryParse(label[afterDot..minorEnd], out var parsedMinor))
            {
                minor = parsedMinor;
            }
        }

        return new SectionOrder(true, major, minor, label);
    }

    /// <inheritdoc />
    public int CompareTo(SectionOrder other)
    {
        // A numbered section comes before an unnumbered one, then the numbers, then the label.
        if (IsNumbered != other.IsNumbered)
        {
            return IsNumbered ? -1 : 1;
        }

        var byMajor = Major.CompareTo(other.Major);
        if (byMajor != 0)
        {
            return byMajor;
        }

        var byMinor = Minor.CompareTo(other.Minor);
        return byMinor != 0 ? byMinor : string.CompareOrdinal(Label, other.Label);
    }
    }
