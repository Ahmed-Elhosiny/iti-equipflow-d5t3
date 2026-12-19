using EquipFlow.Application.Budget.Queries;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using NSubstitute;

namespace EquipFlow.Application.Tests.Budget;

/// <summary>
/// The reviewer's screen had only a user id to print, so it printed "user 000000". The name is
/// resolved where the requests are loaded, so every consumer gets one.
/// </summary>
public sealed class GetPendingBudgetRequestsQueryHandlerTests
{
    [Fact]
    public async Task Handle_AttachesTheRequestersUsernameToEachRequest()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var requests = Substitute.For<IBudgetIncreaseRequestRepository>();
        requests.GetPendingAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<BudgetIncreaseRequest>>(
            [
                new BudgetIncreaseRequest(alice, 25m, "More headroom for the seal procedure."),
                new BudgetIncreaseRequest(bob, 10m, "Rerun the evaluation set."),
                new BudgetIncreaseRequest(alice, 5m, "Second ask from the same person.")
            ]));

        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(alice, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<User?>(new User(alice, "alice.tech", "hash", "Technician")));
        users.GetByIdAsync(bob, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<User?>(new User(bob, "bob.engineer", "hash", "Engineer")));

        var handler = new GetPendingBudgetRequestsQueryHandler(requests, users);

        var result = await handler.Handle(new GetPendingBudgetRequestsQuery(), CancellationToken.None);

        Assert.Equal(["alice.tech", "bob.engineer", "alice.tech"], result.Select(entry => entry.Username));
        // One lookup per distinct user, not one per request.
        await users.Received(1).GetByIdAsync(alice, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheUserRecordIsGone_KeepsTheIdentifierRatherThanAnEmptyName()
    {
        var missing = Guid.NewGuid();
        var requests = Substitute.For<IBudgetIncreaseRequestRepository>();
        requests.GetPendingAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<BudgetIncreaseRequest>>(
            [
                new BudgetIncreaseRequest(missing, 25m, "Reason.")
            ]));

        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(missing, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<User?>(null));

        var handler = new GetPendingBudgetRequestsQueryHandler(requests, users);

        var result = await handler.Handle(new GetPendingBudgetRequestsQuery(), CancellationToken.None);

        var entry = Assert.Single(result);
        Assert.Equal(missing.ToString(), entry.Username);
        Assert.Equal(missing, entry.UserId);
    }
}
