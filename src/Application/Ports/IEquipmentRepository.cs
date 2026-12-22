using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EquipFlow.Application.Ports;

/// <summary>
/// The machine registry: every machine the plant knows about, whether it was added by hand or found
/// in a document.
/// </summary>
public interface IEquipmentRepository
{
    Task<global::EquipFlow.Domain.Equipment?> GetByIdAsync(
        Guid equipmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<global::EquipFlow.Domain.Equipment>> GetAllAsync(
        string? line,
        CancellationToken cancellationToken = default);

    /// <summary>The machine registered under this tag, ignoring case, or null.</summary>
    Task<global::EquipFlow.Domain.Equipment?> GetByTagAsync(
        string tag,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a machine to the registry and saves it.</summary>
    Task AddAsync(
        global::EquipFlow.Domain.Equipment equipment,
        CancellationToken cancellationToken = default);

    /// <summary>The subset of <paramref name="tags"/> that the registry already holds.</summary>
    Task<IReadOnlySet<string>> FindRegisteredTagsAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default);
}
