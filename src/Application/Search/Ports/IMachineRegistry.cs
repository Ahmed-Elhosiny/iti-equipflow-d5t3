namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Answers whether a machine has been registered by hand, whether or not any document covers it.
/// </summary>
/// <remarks>
/// This is the second question the refusal path needs. "The corpus does not mention K-501" and "K-501
/// is a machine nobody has registered" are different situations with different next steps, and only
/// the registry can tell them apart.
/// </remarks>
public interface IMachineRegistry
{
    /// <summary>The subset of <paramref name="tags"/> that the registry holds.</summary>
    Task<IReadOnlySet<string>> FindRegisteredAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default);
}
