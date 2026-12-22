using System.Net;
using System.Net.Http.Json;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.CostGovernor.Queries.Dtos;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class CostGovernorEndpointsTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid CurrentUserId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    // The factory shares one database across this class, so the request tests below use their own
    // users: the requests they create must not show up in the test that counts CurrentUserId's.
    private static readonly Guid RequestOnlyUser =
        Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    private static readonly Guid ReviewOnlyUser =
        Guid.Parse("00000000-0000-0000-0000-0000000000a2");

    private readonly HttpClient client;
    private readonly EquipFlowWebApplicationFactory factory;

    public CostGovernorEndpointsTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetBudgetMe_ReturnsBudget_WhenAuthenticated()
    {
        var budget = new UserBudget(CurrentUserId, Money.FromDecimal(100m));
        var reservationId = Guid.NewGuid();
        budget.TryReserve(reservationId, Money.FromDecimal(10m)).Should().BeTrue();
        budget.Commit(reservationId, Money.FromDecimal(4m));

        var repository = factory.Services.GetRequiredService<IUserBudgetRepository>();
        await repository.AddAsync(budget, CancellationToken.None);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/budget/me");
        request.Headers.Add(TestAuthHandler.RoleHeader, "Technician");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<BudgetSummaryDto>();
        body.Should().NotBeNull();
        body!.Consumed.Should().Be(4m);
        body.Available.Should().Be(96m);
    }

    [Fact]
    public async Task GetBudgetMe_Returns401_WhenUnauthenticated()
    {
        using var response = await client.GetAsync("/api/budget/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMyBudgetIncreaseRequests_ReturnsOnlyOwnRequests_WithReviewStatus()
    {
        var otherUserId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var pendingRequest = new BudgetIncreaseRequest(CurrentUserId, 120m, "Additional parts");
        await Task.Delay(TimeSpan.FromMilliseconds(20));
        var rejectedRequest = new BudgetIncreaseRequest(CurrentUserId, 150m, "Additional labor");
        rejectedRequest.Reject(otherUserId);
        var otherUserRequest = new BudgetIncreaseRequest(otherUserId, 200m, "Other user's request");

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
            dbContext.BudgetIncreaseRequests.AddRange(pendingRequest, rejectedRequest, otherUserRequest);
            await dbContext.SaveChangesAsync();
        }

        using var userARequest = CreateAuthenticatedRequest(CurrentUserId);
        using var userAResponse = await client.SendAsync(userARequest);

        userAResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var userARequests = await userAResponse.Content
            .ReadFromJsonAsync<List<BudgetIncreaseRequestResponse>>();
        userARequests.Should().NotBeNull();
        userARequests.Should().HaveCount(2);
        userARequests![0].Id.Should().Be(rejectedRequest.Id);
        userARequests[0].RequestedAmount.Should().Be(150m);
        userARequests[0].Reason.Should().Be("Additional labor");
        userARequests[0].Status.Should().Be("Rejected");
        userARequests[0].CreatedAt.Should().NotBe(default);
        userARequests[0].ReviewedAt.Should().NotBeNull();
        userARequests[1].Id.Should().Be(pendingRequest.Id);
        userARequests[1].RequestedAmount.Should().Be(120m);
        userARequests[1].Reason.Should().Be("Additional parts");
        userARequests[1].Status.Should().Be("Pending");
        userARequests[1].CreatedAt.Should().NotBe(default);
        userARequests[1].ReviewedAt.Should().BeNull();

        using var userBRequest = CreateAuthenticatedRequest(otherUserId);
        using var userBResponse = await client.SendAsync(userBRequest);

        userBResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var userBRequests = await userBResponse.Content
            .ReadFromJsonAsync<List<BudgetIncreaseRequestResponse>>();
        userBRequests.Should().NotBeNull();
        userBRequests.Should().ContainSingle()
            .Which.Id.Should().Be(otherUserRequest.Id);
    }

    [Theory]
    [InlineData("Supervisor")]
    [InlineData("Manager")]
    public async Task RequestBudgetIncrease_FromARoleThatSetsLimitsDirectly_IsForbidden(string role)
    {
        // A Manager sets a limit outright, and a Supervisor has no allowance to raise, so asking
        // would only give them a request nobody may approve for them.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/budgets/me/increase-request")
        {
            Content = JsonContent.Create(new { Amount = 250m, Reason = "More headroom" }),
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, RequestOnlyUser.ToString());

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("Engineer")]
    [InlineData("Technician")]
    public async Task RequestBudgetIncrease_FromTheRolesThatCannotSetLimits_IsAccepted(string role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/budgets/me/increase-request")
        {
            Content = JsonContent.Create(new { Amount = 250m, Reason = "More headroom" }),
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, RequestOnlyUser.ToString());

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ReviewBudgetRequest_ByThePersonWhoAsked_IsForbidden()
    {
        var ownRequest = new BudgetIncreaseRequest(ReviewOnlyUser, 400m, "More headroom");
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
            dbContext.BudgetIncreaseRequests.Add(ownRequest);
            await dbContext.SaveChangesAsync();
        }

        using var review = ReviewRequest(ownRequest.Id, reviewerId: ReviewOnlyUser, "Manager");
        using var response = await client.SendAsync(review);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // The refusal has to leave the request alone, or a 403 would still have spent the ask.
        using var verify = factory.Services.CreateScope();
        var stored = await verify.ServiceProvider
            .GetRequiredService<EquipFlowDbContext>()
            .BudgetIncreaseRequests.FindAsync(ownRequest.Id);
        stored!.Status.Should().Be(BudgetRequestStatus.Pending);
        stored.ReviewedByUserId.Should().BeNull();
    }

    [Fact]
    public async Task ReviewBudgetRequest_BySomeoneElse_IsAccepted()
    {
        var otherUserId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var request = new BudgetIncreaseRequest(ReviewOnlyUser, 300m, "More headroom");
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
            dbContext.BudgetIncreaseRequests.Add(request);
            await dbContext.SaveChangesAsync();
        }

        using var review = ReviewRequest(request.Id, reviewerId: otherUserId, "Manager");
        using var response = await client.SendAsync(review);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var verify = factory.Services.CreateScope();
        var stored = await verify.ServiceProvider
            .GetRequiredService<EquipFlowDbContext>()
            .BudgetIncreaseRequests.FindAsync(request.Id);
        stored!.Status.Should().Be(BudgetRequestStatus.Approved);
        stored.ReviewedByUserId.Should().Be(otherUserId);
    }

    private static HttpRequestMessage ReviewRequest(Guid requestId, Guid reviewerId, string role)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/budgets/increase-requests/{requestId}/review")
        {
            Content = JsonContent.Create(new { IsApproved = true }),
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, reviewerId.ToString());
        return request;
    }

    private static HttpRequestMessage CreateAuthenticatedRequest(Guid userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/budgets/me/increase-requests");
        request.Headers.Add(TestAuthHandler.RoleHeader, "Technician");
        request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        return request;
    }

    private sealed record BudgetIncreaseRequestResponse(
        Guid Id,
        decimal RequestedAmount,
        string Reason,
        string Status,
        DateTimeOffset CreatedAt,
        DateTimeOffset? ReviewedAt);
}