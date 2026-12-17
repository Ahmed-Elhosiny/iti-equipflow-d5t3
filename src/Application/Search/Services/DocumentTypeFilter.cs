using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Resolves the document type a search was asked to filter on.
/// </summary>
/// <remarks>
/// Only an exact enum name counts, case-insensitively. An unknown value means no filter rather than
/// a filter on whatever the first enum member happens to be, and a number is not a name.
/// </remarks>
public static class DocumentTypeFilter
{
    public static DocumentType? Resolve(string? documentType)
    {
        if (string.IsNullOrWhiteSpace(documentType))
        {
            return null;
        }

        var trimmed = documentType.Trim();
        foreach (var name in Enum.GetNames<DocumentType>())
        {
            if (string.Equals(name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return Enum.Parse<DocumentType>(name);
            }
        }

        return null;
    }
}
