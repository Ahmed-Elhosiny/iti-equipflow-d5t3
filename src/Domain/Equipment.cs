namespace EquipFlow.Domain;

public class Equipment
{
    public Guid Id { get; } 
    
    /// <summary>
    /// The machine's tag, the same shape a question uses to name it: P-101, K-501, MCC-3B.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The name people call it: "Cooling water pump". Null when nobody has named it, in which case
    /// the tag is the only name it has.
    /// </summary>
    public string? DisplayName { get; set; }

    public string? SerialNumber { get; set; }

    /// <summary>The production line the machine sits on, when it is known.</summary>
    public string? Line { get; set; }

    /// <summary>
    /// What kind of machine it is, in the plant's own words: pump, compressor, switchgear.
    /// </summary>
    public string? Type { get; set; }

    /// <summary>
    /// When the machine was added to the registry. Null for the rows that ship with the seed.
    /// </summary>
    public DateTimeOffset? RegisteredAtUtc { get; set; }

    /// <summary>Who added it. Null for the rows that ship with the seed.</summary>
    public string? RegisteredByUserId { get; set; }

    public Equipment()
    {
        Id = Guid.NewGuid();
    }
}