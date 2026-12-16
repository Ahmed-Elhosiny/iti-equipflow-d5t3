using EquipFlow.Application.Ports;
using EquipFlow.Application.Users.Commands;
using EquipFlow.Domain.Constants;
using EquipFlow.Domain.Entities;
using MediatR;

namespace EquipFlow.Application.Users.Handlers;

public sealed class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResult>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<CreateUserResult> Handle(
        CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var username = command.Username.Trim();
        var role = Roles.Canonical(command.Role)
            ?? throw new ArgumentException("Unknown role.", nameof(command.Role));

        if (string.IsNullOrWhiteSpace(command.CreatedByUserId))
        {
            throw new ArgumentException("CreatedByUserId cannot be empty.", nameof(command.CreatedByUserId));
        }

        // Case-insensitive, so "Ahmed" cannot be created next to "ahmed".
        if (await _userRepository.UsernameExistsAsync(username, cancellationToken))
        {
            throw new InvalidOperationException($"The username '{username}' is already taken.");
        }

        var user = new User(
            Guid.NewGuid(),
            username,
            _passwordHasher.Hash(command.Password),
            role,
            isActive: true,
            createdByUserId: command.CreatedByUserId,
            createdAtUtc: DateTimeOffset.UtcNow);

        await _userRepository.AddAsync(user, cancellationToken);

        return new CreateUserResult(user.Id, user.Username, user.Role);
    }
}
