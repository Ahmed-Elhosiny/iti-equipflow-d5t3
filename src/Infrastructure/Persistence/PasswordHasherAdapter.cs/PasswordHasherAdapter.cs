using EquipFlow.Application.Ports;

namespace EquipFlow.Infrastructure.Persistence;

/// <summary>
/// Adapts the static <see cref="PasswordHasher"/> to the application port. The hash format is
/// unchanged, so passwords written through this adapter verify on the existing login path.
/// </summary>
public sealed class PasswordHasherAdapter : IPasswordHasher
{
    public string Hash(string password) => PasswordHasher.Hash(password);
}
