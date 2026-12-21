using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using EquipFlow.WebApi.Authentication;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Authentication;

/// <summary>
/// The guard that decides whether a token may still be used. It is what makes a deletion take effect
/// on the next request instead of at the next token expiry.
/// </summary>
public sealed class ActiveAccountGuardTests
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-0000-0000-0000-0000000000aa");

    private readonly IUserRepository users = Substitute.For<IUserRepository>();

    [Fact]
    public async Task A_TokenForAnActiveAccount_IsUsable()
    {
        users.GetByIdAsync(UserId, Arg.Any<CancellationToken>())
            .Returns(new User(UserId, "crew", "hash", "Technician"));

        (await ActiveAccountGuard.IsUsableAsync(users, UserId.ToString())).Should().BeTrue();
    }

    [Fact]
    public async Task A_TokenForADeactivatedAccount_IsRefused()
    {
        var account = new User(UserId, "crew", "hash", "Technician");
        account.Deactivate();
        users.GetByIdAsync(UserId, Arg.Any<CancellationToken>()).Returns(account);

        (await ActiveAccountGuard.IsUsableAsync(users, UserId.ToString())).Should().BeFalse();
    }

    [Fact]
    public async Task A_TokenForAnAccountThatNoLongerExists_IsRefused()
    {
        users.GetByIdAsync(UserId, Arg.Any<CancellationToken>()).Returns((User?)null);

        (await ActiveAccountGuard.IsUsableAsync(users, UserId.ToString())).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task A_SubjectThatIsNotAnAccountId_IsRefused(string subject)
    {
        (await ActiveAccountGuard.IsUsableAsync(users, subject)).Should().BeFalse();
    }
}
