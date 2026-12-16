namespace EquipFlow.Domain.Constants;

/// <summary>
/// The roles the application recognises. A role is stored as a string on the user record and
/// issued as a claim in the token, so this is the single source of truth for the set.
/// </summary>
public static class Roles
{
    public const string Technician = "Technician";
    public const string Engineer = "Engineer";
    public const string Manager = "Manager";
    public const string Supervisor = "Supervisor";

    public static IReadOnlyList<string> All { get; } = [Technician, Engineer, Manager, Supervisor];

    public static bool IsKnown(string? role) => Canonical(role) is not null;

    /// <summary>
    /// Returns the role in its canonical casing when it matches a known role, ignoring case,
    /// or null when it is not a role the application recognises.
    /// </summary>
    public static string? Canonical(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        var candidate = role.Trim();
        foreach (var known in All)
        {
            if (string.Equals(known, candidate, StringComparison.OrdinalIgnoreCase))
            {
                return known;
            }
        }

        return null;
    }
}
