using EquipFlow.Application.Ports;
using EquipFlow.Domain.Enums;
using MediatR;

namespace EquipFlow.Application.Machines.Queries;

/// <summary>
/// Every machine the plant knows about: the ones added by hand, and the ones a document names.
/// </summary>
public sealed record GetMachinesQuery : IRequest<IReadOnlyList<MachineDto>>;

/// <summary>
/// A machine as the machines page shows it.
/// </summary>
/// <param name="Tag">The tag a question would use to name it, such as K-501.</param>
/// <param name="Name">Its name. The tag itself when nobody has named it.</param>
/// <param name="Line">The line it sits on, when known.</param>
/// <param name="Type">What kind of machine it is, when known.</param>
/// <param name="DocumentCount">How many ready documents are filed under it.</param>
/// <param name="Source">
/// <c>registered</c> when somebody added it, <c>corpus</c> when it is only known because a document
/// is filed under it. The difference matters: a registered machine with no documents is a machine
/// waiting for its manual, and the answer screen says exactly that.
/// </param>
public sealed record MachineDto(
    string Tag,
    string Name,
    string? Line,
    string? Type,
    int DocumentCount,
    string Source);

public sealed class GetMachinesQueryHandler(
    IEquipmentRepository equipment,
    IDocumentRepository documents)
    : IRequestHandler<GetMachinesQuery, IReadOnlyList<MachineDto>>
{
    public async Task<IReadOnlyList<MachineDto>> Handle(
        GetMachinesQuery request,
        CancellationToken cancellationToken)
    {
        var registered = await equipment.GetAllAsync(null, cancellationToken);

        var ready = (await documents.GetAllAsync(cancellationToken))
            .Where(document => document.Status == DocumentStatus.Ready)
            .ToList();

        var placements = ready.Count == 0
            ? []
            : await documents.GetPlacementsAsync(
                ready.Select(document => document.Id).ToList(),
                cancellationToken);

        var corpus = placements
            .Where(placement => !string.IsNullOrWhiteSpace(placement.Equipment))
            .GroupBy(placement => placement.Equipment!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => (Count: group.Count(), Line: group.Select(p => p.ProductionLine)
                    .FirstOrDefault(line => !string.IsNullOrWhiteSpace(line))),
                StringComparer.OrdinalIgnoreCase);

        var machines = new List<MachineDto>();

        foreach (var machine in registered)
        {
            var tag = machine.Name.Trim();
            machines.Add(new MachineDto(
                tag,
                string.IsNullOrWhiteSpace(machine.DisplayName) ? tag : machine.DisplayName,
                machine.Line,
                machine.Type,
                corpus.TryGetValue(tag, out var found) ? found.Count : 0,
                "registered"));
        }

        foreach (var entry in corpus)
        {
            if (registered.Any(machine =>
                    string.Equals(machine.Name.Trim(), entry.Key, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            machines.Add(new MachineDto(
                entry.Key,
                entry.Key,
                entry.Value.Line,
                null,
                entry.Value.Count,
                "corpus"));
        }

        return machines
            .OrderBy(machine => machine.Tag, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
