using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Domain.Constants;
using FluentAssertions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// The cost refusal is the twist the assessment is built around, and it could not be reached on
/// camera because the seeded budget is $100. A manager or supervisor can now set a user's limit.
/// </summary>
public sealed class SetUserBudgetEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");

    private readonly HttpClient client;

    public SetUserBudgetEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData(Roles.Manager)]
    [InlineData(Roles.Supervisor)]
    public async Task SetUserBudget_AsManagerOrSupervisor_ReturnsTheNewLimit(string actorRole)
    {
        var target = Guid.NewGuid();
        using var request = CreateRequest(actorRole, target, 0.01m);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = document.RootElement;
        body.GetProperty("userId").GetGuid().Should().Be(target);
        body.GetProperty("totalLimit").GetDecimal().Should().Be(0.01m);
        body.GetProperty("available").GetDecimal().Should().Be(0.01m);
        body.GetProperty("consumed").GetDecimal().Should().Be(0m);
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    public async Task SetUserBudget_WhenTheCallerMayNotSetBudgets_Returns403(string actorRole)
    {
        using var request = CreateRequest(actorRole, Guid.NewGuid(), 0.01m);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SetUserBudget_WithoutAuthentication_Returns401()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/budgets/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new { limitAmount = 0.01m })
        };

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SetUserBudget_WithANegativeAmount_Returns400()
    {
        using var request = CreateRequest(Roles.Manager, Guid.NewGuid(), -1m);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SetUserBudget_RaisesAndLowersTheSameBudget()
    {
        var target = Guid.NewGuid();

        using (var lower = CreateRequest(Roles.Manager, target, 0.01m))
        using (var lowerResponse = await client.SendAsync(lower))
        {
            lowerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var raise = CreateRequest(Roles.Manager, target, 5m);
        using var raiseResponse = await client.SendAsync(raise);

        raiseResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await raiseResponse.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("totalLimit").GetDecimal().Should().Be(5m);
        document.RootElement.GetProperty("available").GetDecimal().Should().Be(5m);
    }

    private static HttpRequestMessage CreateRequest(string actorRole, Guid targetUserId, decimal amount)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/budgets/{targetUserId}")
        {
            Content = JsonContent.Create(new { limitAmount = amount })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());
        return request;
    }
}
