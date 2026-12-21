using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Constants;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// Deleting an account deactivates it. These tests hold the two halves of that: the account stops
/// working, and everything it is named on survives.
/// </summary>
public sealed class DeactivateUserEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public DeactivateUserEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Delete_AsManager_DeactivatesTheAccountAndTakesItOutOfTheCrewList()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Gone from the crew list.
        var crew = await GetCrewAsync(Roles.Manager);
        crew.Should().NotContain(entry => entry.GetProperty("id").GetGuid() == account.Id);

        // Still in the database, just out of service: the row is what documents, work orders and
        // spend rows point at.
        var stored = await LoadAccountAsync(account.Id);
        stored.Should().NotBeNull();
        stored!.IsActive.Should().BeFalse();
        stored.Username.Should().Be(account.Username);
    }

    [Fact]
    public async Task Delete_AsManager_OfTheirOwnAccount_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Manager, Roles.Supervisor);

        using var response = await DeleteAsync(account.Id, Roles.Manager, account.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_AsSupervisor_OfAnEngineer_Succeeds()
    {
        var account = await CreateAccountAsync(Roles.Engineer, Roles.Manager);

        using var response = await DeleteAsync(account.Id, Roles.Supervisor, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_AsSupervisor_OfATechnician_Succeeds()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeleteAsync(account.Id, Roles.Supervisor, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_AsSupervisor_OfAManager_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Manager, Roles.Supervisor);

        using var response = await DeleteAsync(account.Id, Roles.Supervisor, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_AsSupervisor_OfAnotherSupervisor_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Supervisor, Roles.Supervisor);

        using var response = await DeleteAsync(account.Id, Roles.Supervisor, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_AsManager_OfASupervisor_Succeeds()
    {
        // A Manager may delete anyone but themselves, a Supervisor included.
        var account = await CreateAccountAsync(Roles.Supervisor, Roles.Supervisor);

        using var response = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    public async Task Delete_WhenTheCallerMayNotManageAccounts_Returns403(string actorRole)
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeleteAsync(account.Id, actorRole, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_WithoutAuthentication_Returns401()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{account.Id}");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Delete_AnAccountThatDoesNotExist_Returns404()
    {
        using var response = await DeleteAsync(Guid.NewGuid(), Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_Twice_IsTheSameOutcomeAndNotAnError()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var first = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());
        using var second = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_ThenSigningInWithThatAccount_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var login = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                username = account.Username,
                password = Password
            })
        };

        using var loginResponse = await client.SendAsync(login);

        loginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private const string Password = "plant-floor-2026";

    private async Task<(Guid Id, string Username)> CreateAccountAsync(string role, string createdByRole)
    {
        var username = "crew-" + Guid.NewGuid().ToString("N")[..12];

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new { username, password = Password, role })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, createdByRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, Guid.NewGuid().ToString());

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (document.RootElement.GetProperty("id").GetGuid(), username);
    }

    private async Task<HttpResponseMessage> DeleteAsync(Guid id, string actorRole, Guid actorId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{id}");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, actorId.ToString());

        return await client.SendAsync(request);
    }

    private async Task<List<JsonElement>> GetCrewAsync(string actorRole)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, Guid.NewGuid().ToString());

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.EnumerateArray().Select(entry => entry.Clone()).ToList();
    }

    private async Task<EquipFlow.Domain.Entities.User?> LoadAccountAsync(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        return await users.GetByIdAsync(id, CancellationToken.None);
    }
}
