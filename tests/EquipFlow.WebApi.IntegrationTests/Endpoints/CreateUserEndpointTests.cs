using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Domain.Constants;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class CreateUserEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private const string ValidPassword = "plant-floor-2026";

    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public CreateUserEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData(Roles.Manager, Roles.Technician)]
    [InlineData(Roles.Manager, Roles.Engineer)]
    [InlineData(Roles.Manager, Roles.Manager)]
    [InlineData(Roles.Manager, Roles.Supervisor)]
    public async Task CreateUser_WhenActorMayCreateThatRole_Returns201WithIdUsernameAndRole(
        string actorRole,
        string targetRole)
    {
        var username = NewUsername();
        using var request = CreateRequest(actorRole, username, ValidPassword, targetRole);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var raw = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(raw);
        var body = document.RootElement;

        body.GetProperty("id").GetGuid().Should().NotBeEmpty();
        body.GetProperty("username").GetString().Should().Be(username);
        body.GetProperty("role").GetString().Should().Be(targetRole);

        // The password and its hash never travel back to the caller.
        raw.Should().NotContain(ValidPassword);
        raw.ToLowerInvariant().Should().NotContain("password");

        var created = await FindUserAsync(username);
        created.Should().NotBeNull();
        created!.Role.Should().Be(targetRole);
        created.IsActive.Should().BeTrue();
        created.PasswordHash.Should().NotBe(ValidPassword);
        PasswordHasher.Verify(ValidPassword, created.PasswordHash).Should().BeTrue();

        // The account records who created it, the way a work order decision records its actor.
        created.CreatedByUserId.Should().Be(ActorId.ToString());
        created.CreatedAtUtc.Should().NotBeNull();
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Supervisor)]
    public async Task CreateUser_WhenActorMayNotCreateAccounts_Returns403AndCreatesNothing(string actorRole)
    {
        var username = NewUsername();
        using var request = CreateRequest(actorRole, username, ValidPassword, Roles.Technician);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await FindUserAsync(username)).Should().BeNull();
    }

    [Fact]
    public async Task CreateUser_WhenASupervisorTriesToCreateASupervisor_Returns403AndCreatesNothing()
    {
        // Accounts are the manager's now, so the one role that can mint a supervisor is the manager.
        var username = NewUsername();
        using var request = CreateRequest(Roles.Supervisor, username, ValidPassword, Roles.Supervisor);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await FindUserAsync(username)).Should().BeNull();
    }

    [Fact]
    public async Task CreateUser_WhenUsernameAlreadyExists_Returns409()
    {
        var username = NewUsername();
        using (var first = CreateRequest(Roles.Manager, username, ValidPassword, Roles.Technician))
        using (var firstResponse = await client.SendAsync(first))
        {
            firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        using var request = CreateRequest(Roles.Manager, username, "another-password-2026", Roles.Engineer);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var raw = await response.Content.ReadAsStringAsync();
        // The refusal says the name is reserved by a deleted login, not merely "taken": a manager
        // who just deleted that login would otherwise read the pair as a bug.
        raw.Should().Contain("cannot be used");
        raw.Should().Contain("Choose a different name.");
    }

    [Fact]
    public async Task CreateUser_WhenUsernameDiffersOnlyByCase_Returns409()
    {
        var username = NewUsername();
        using (var first = CreateRequest(Roles.Manager, username, ValidPassword, Roles.Technician))
        using (var firstResponse = await client.SendAsync(first))
        {
            firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        using var request = CreateRequest(
            Roles.Manager,
            username.ToUpperInvariant(),
            ValidPassword,
            Roles.Technician);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("ab", ValidPassword, Roles.Technician, "username")]
    [InlineData("", ValidPassword, Roles.Technician, "username")]
    [InlineData("has space", ValidPassword, Roles.Technician, "username")]
    [InlineData("valid-name", "short", Roles.Technician, "password")]
    [InlineData("valid-name", "", Roles.Technician, "password")]
    [InlineData("valid-name", ValidPassword, "Administrator", "role")]
    [InlineData("valid-name", ValidPassword, "", "role")]
    public async Task CreateUser_WhenFieldIsInvalid_Returns400WithFieldError(
        string username,
        string password,
        string role,
        string expectedField)
    {
        using var request = CreateRequest(Roles.Manager, username, password, role);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var raw = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(raw);
        var errors = document.RootElement.GetProperty("errors");
        errors.TryGetProperty(expectedField, out var fieldErrors).Should().BeTrue();
        fieldErrors.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateUser_WhenPasswordMatchesUsername_Returns400()
    {
        var username = NewUsername();
        using var request = CreateRequest(Roles.Manager, username, username, Roles.Technician);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateUser_WithoutAuthentication_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new
            {
                username = NewUsername(),
                password = ValidPassword,
                role = Roles.Technician
            })
        };

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static HttpRequestMessage CreateRequest(
        string? actorRole,
        string username,
        string password,
        string role)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new { username, password, role })
        };

        if (actorRole is not null)
        {
            request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
            request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());
        }

        return request;
    }

    private async Task<EquipFlow.Domain.Entities.User?> FindUserAsync(string username)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        return await context.Users.SingleOrDefaultAsync(user => user.Username == username);
    }

    private static string NewUsername() => "user-" + Guid.NewGuid().ToString("N")[..12];
}
