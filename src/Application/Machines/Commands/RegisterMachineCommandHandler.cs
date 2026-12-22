using System.Text.RegularExpressions;
using EquipFlow.Application.Machines.Exceptions;
using EquipFlow.Application.Machines.Queries;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.Application.Machines.Commands;

/// <summary>
/// Adds a machine to the registry.
/// </summary>
/// <remarks>
/// The tag is the part that has to be right: it is what a question names, and it is the same shape
/// the equipment extractor reads, so a registered machine is one the refusal gate can recognise in a
/// question. Anything else would register a machine nothing could ever ask about.
/// </remarks>
public sealed partial class RegisterMachineCommandHandler(IEquipmentRepository equipment)
    : IRequestHandler<RegisterMachineCommand, MachineDto>
{
    /// <summary>The longest tag accepted.</summary>
    public const int MaximumTagLength = 32;

    /// <summary>The longest name accepted.</summary>
    public const int MaximumNameLength = 200;

    /// <summary>
    /// The tag shape a question can name: one to three letters, a dash, two to four digits, and an
    /// optional short suffix. The same shape <c>EquipmentTagExtractor</c> reads out of a question.
    /// </summary>
    [GeneratedRegex("^[A-Za-z]{1,3}-\\d{2,4}(-[A-Za-z0-9]{1,4})?$", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    public async Task<MachineDto> Handle(
        RegisterMachineCommand command,
        CancellationToken cancellationToken)
    {
        var actorRole = Roles.Canonical(command.ActorRole);
        if (!string.Equals(actorRole, Roles.Manager, StringComparison.Ordinal))
        {
            throw new MachineRegistrationNotAllowedException(command.ActorRole);
        }

        var tag = (command.Tag ?? string.Empty).Trim();

        if (tag.Length == 0)
        {
            throw new ArgumentException("Enter the machine tag, for example K-501.", nameof(command));
        }

        if (tag.Length > MaximumTagLength || !TagPattern().IsMatch(tag))
        {
            throw new ArgumentException(
                "A tag looks like K-501: one to three letters, a dash, then two to four digits.",
                nameof(command));
        }

        var name = (command.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            throw new ArgumentException("Enter the machine's name.", nameof(command));
        }

        if (name.Length > MaximumNameLength)
        {
            throw new ArgumentException(
                $"The name is at most {MaximumNameLength} characters.",
                nameof(command));
        }

        var existing = await equipment.GetByTagAsync(tag, cancellationToken);
        if (existing is not null)
        {
            throw new MachineTagAlreadyRegisteredException(existing.Name);
        }

        var machine = new EquipFlow.Domain.Equipment
        {
            Name = tag,
            DisplayName = name,
            Line = string.IsNullOrWhiteSpace(command.Line) ? null : command.Line.Trim(),
            Type = string.IsNullOrWhiteSpace(command.Type) ? null : command.Type.Trim(),
            RegisteredAtUtc = DateTimeOffset.UtcNow,
            RegisteredByUserId = command.ActorId
        };

        await equipment.AddAsync(machine, cancellationToken);

        return new MachineDto(machine.Name, name, machine.Line, machine.Type, 0, "registered");
    }
}
