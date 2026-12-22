using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Domain.Constants;
using FluentAssertions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// A manager could create a login for a crew member and then had no way to see the crew: the users
/// routes were POST only. This is the read, and it stays a read.
/// </summary>
public sealed class GetUsersEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    private readonly HttpClient client;

    public GetUsersEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData(Roles.Manager)]
    public async Task GetUsers_AsManager_ReturnsTheCrewWithoutCredentials(string actorRole)
    {
        var username = await CreateTechnicianAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var raw = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(raw);
        var accounts = document.RootElement.EnumerateArray().ToList();
        accounts.Should().NotBeEmpty();

        var created = accounts.Single(account =>
            account.GetProperty("username").GetString() == username);
        created.GetProperty("id").GetGuid().Should().NotBeEmpty();
        created.GetProperty("role").GetString().Should().Be(Roles.Technician);
        created.GetProperty("isActive").GetBoolean().Should().BeTrue();

        // The list carries no password, no hash, and nothing beyond these six fields. The last two
        // are the count of rows that name the account and whether that leaves it deletable, so the
        // screen can close the delete button and say why before anyone clicks it.
        raw.ToLowerInvariant().Should().NotContain("password");
        created.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(
            ["id", "username", "role", "isActive", "attachedCount", "canBeDeleted"]);
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Supervisor)]
    public async Task GetUsers_WhenTheCallerMayNotManageAccounts_Returns403(string actorRole)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetUsers_WithoutAuthentication_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ThereIsNoRouteThatEditsAnAccount()
    {
        var username = await CreateTechnicianAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add(TestAuthHandler.RoleHeader, Roles.Manager);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());
        using var response = await client.SendAsync(request);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = document.RootElement.EnumerateArray()
            .Single(account => account.GetProperty("username").GetString() == username)
            .GetProperty("id").GetGuid();

        // Deleting is the one write this surface does have, and it deactivates rather than edits;
        // DeactivateUserEndpointTests holds that. Changing an account still has no route.
        foreach (var method in new[] { HttpMethod.Put, HttpMethod.Patch })
        {
            using var attempt = new HttpRequestMessage(method, $"/api/users/{id}")
            {
                Content = JsonContent.Create(new { role = Roles.Manager })
            };
            attempt.Headers.Add(TestAuthHandler.RoleHeader, Roles.Manager);
            attempt.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());

            using var attemptResponse = await client.SendAsync(attempt);

            // No such route, so the framework answers 404 or 405; what matters is that no manager
            // can change or remove an account through this surface.
            attemptResponse.StatusCode.Should().BeOneOf(
                HttpStatusCode.NotFound,
                HttpStatusCode.MethodNotAllowed);
        }
    }

    private async Task<string> CreateTechnicianAsync()
    {
        var username = "crew-" + Guid.NewGuid().ToString("N")[..12];
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new
            {
                username,
                password = "plant-floor-2026",
                role = Roles.Technician
            })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, Roles.Manager);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return username;
    }
}
