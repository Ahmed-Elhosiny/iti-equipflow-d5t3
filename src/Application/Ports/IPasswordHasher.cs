namespace EquipFlow.Application.Ports;

/// <summary>
/// Hashes a plain-text password for storage. The implementation uses the same routine the login
/// path verifies with, so an account created through it can sign in straight away.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
}
