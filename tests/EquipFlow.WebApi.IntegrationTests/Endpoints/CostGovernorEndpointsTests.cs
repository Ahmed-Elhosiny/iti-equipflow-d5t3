using System.Net;
using System.Net.Http.Json;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.CostGovernor.Queries.Dtos;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using EquipFlow.Domain.Entities;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class CostGovernorEndpointsTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid CurrentUserId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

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