using MediatR;

namespace EquipFlow.Application.Machines.Commands;

/// <summary>
/// Adds a machine to the registry, so a question about it can be told apart from a question about a
/// tag nobody has ever registered.
/// </summary>
public sealed record RegisterMachineCommand(
    string? Tag,
    string? Name,
    string? Line,
    string? Type,
    string ActorRole,
    string? ActorId) : IRequest<EquipFlow.Application.Machines.Queries.MachineDto>;
