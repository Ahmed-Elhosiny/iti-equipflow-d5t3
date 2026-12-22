using EquipFlow.Application.Ports;
using EquipFlow.Application.Search.Ports;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Reads the machine registry for the refusal path.
/// </summary>
public sealed class MachineRegistryLookup(IEquipmentRepository equipment) : IMachineRegistry
{
    public Task<IReadOnlySet<string>> FindRegisteredAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default) =>
        equipment.FindRegisteredTagsAsync(tags, cancellationToken);
}
