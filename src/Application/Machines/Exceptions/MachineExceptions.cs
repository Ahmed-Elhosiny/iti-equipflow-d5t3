namespace EquipFlow.Application.Machines.Exceptions;

/// <summary>
/// Thrown when an account that may not change the registry tries to.
/// </summary>
/// <remarks>
/// The route already limits creation to Manager and Supervisor; this is the same rule applied in the
/// handler, like the budget review and account deletion guards.
/// </remarks>
public sealed class MachineRegistrationNotAllowedException(string role)
    : Exception("Only a Manager or a Supervisor may add a machine.")
{
    /// <summary>Gets the role that tried.</summary>
    public string Role { get; } = role;
}

/// <summary>
/// Thrown when the tag is already in the registry.
/// </summary>
public sealed class MachineTagAlreadyRegisteredException(string tag)
    : Exception($"A machine with the tag '{tag}' is already registered.")
{
    /// <summary>Gets the tag that was already there.</summary>
    public string Tag { get; } = tag;
}
