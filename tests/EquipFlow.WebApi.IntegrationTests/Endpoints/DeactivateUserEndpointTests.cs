using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Constants;
using EquipFlow.Domain.Entities;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// Deactivating an account takes it out of service and keeps the row; deleting is only allowed when
/// nothing names the account. These tests hold both halves: the account stops working and stays on the
/// crew list, and a delete of an account with any history attached is refused with the count.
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
    public async Task Deactivate_AsManager_TakesTheAccountOutOfServiceAndKeepsItOnTheCrewList()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Still on the crew list, marked inactive, so the manager can see who is out and put them back.
        var crew = await GetCrewAsync(Roles.Manager);
        var listed = crew.Should().ContainSingle(entry => entry.GetProperty("id").GetGuid() == account.Id).Subject;
        listed.GetProperty("isActive").GetBoolean().Should().BeFalse();

        // Still in the database, just out of service: the row is what documents, work orders and
        // spend rows point at.
        var stored = await LoadAccountAsync(account.Id);
        stored.Should().NotBeNull();
        stored!.IsActive.Should().BeFalse();
        stored.Username.Should().Be(account.Username);
    }

    [Fact]
    public async Task Deactivate_AsManager_OfTheirOwnAccount_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Manager, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, Roles.Manager, account.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_AsSupervisor_OfAnEngineer_IsRefused()
    {
        // Accounts belong to the manager, so a supervisor cannot delete anyone, the crew included.
        var account = await CreateAccountAsync(Roles.Engineer, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, Roles.Supervisor, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_AsManager_OfASupervisor_Succeeds()
    {
        // A Manager may delete anyone but themselves, a Supervisor included.
        var account = await CreateAccountAsync(Roles.Supervisor, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Supervisor)]
    public async Task Deactivate_WhenTheCallerMayNotManageAccounts_Returns403(string actorRole)
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, actorRole, Guid.NewGuid());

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
    public async Task Deactivate_AnAccountThatDoesNotExist_Returns404()
    {
        using var response = await DeactivateAsync(Guid.NewGuid(), Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deactivate_Twice_IsTheSameOutcomeAndNotAnError()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var first = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid());
        using var second = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid());

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Deactivate_ThenSigningInWithThatAccount_IsRefused()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid());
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

    [Fact]
    public async Task Deactivate_ThenReactivate_PutsTheAccountBack()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using (var off = await DeactivateAsync(account.Id, Roles.Manager, Guid.NewGuid()))
        {
            off.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeFalse();

        using var back = await ReactivateAsync(account.Id, Roles.Manager);

        back.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAccountAsync(account.Id))!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_OfAnAccountWithNothingAttached_RemovesTheRow()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);

        using var response = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAccountAsync(account.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Delete_OfAnAccountWithAWorkOrder_IsRefusedWithTheCount()
    {
        var account = await CreateAccountAsync(Roles.Technician, Roles.Manager);
        await GiveTheAccountAWorkOrderAsync(account.Id);

        using var response = await DeleteAsync(account.Id, Roles.Manager, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().Contain("cannot be deleted");
        raw.Should().Contain("1 work order raised");
        raw.Should().Contain("Deactivate it instead");

        // The refusal has to leave the account alone, or a refused delete would still have removed it.
        (await LoadAccountAsync(account.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task CrewList_CarriesTheAttachedCountSoTheScreenCanCloseDeleteBeforeTheClick()
    {
        var fresh = await CreateAccountAsync(Roles.Technician, Roles.Manager);
        var used = await CreateAccountAsync(Roles.Technician, Roles.Manager);
        await GiveTheAccountAWorkOrderAsync(used.Id);

        var crew = await GetCrewAsync(Roles.Manager);

        var freshRow = crew.Single(entry => entry.GetProperty("id").GetGuid() == fresh.Id);
        freshRow.GetProperty("attachedCount").GetInt32().Should().Be(0);
        freshRow.GetProperty("canBeDeleted").GetBoolean().Should().BeTrue();

        var usedRow = crew.Single(entry => entry.GetProperty("id").GetGuid() == used.Id);
        usedRow.GetProperty("attachedCount").GetInt32().Should().BeGreaterThan(0);
        usedRow.GetProperty("canBeDeleted").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Delete_OfAnAccountThatCreatedOtherLogins_IsRefused()
    {
        var manager = await CreateAccountAsync(Roles.Manager, Roles.Manager);
        await CreateAccountAsync(Roles.Technician, Roles.Manager, manager.Id);

        using var response = await DeleteAsync(manager.Id, Roles.Manager, Guid.NewGuid());

        // The manager created logins, so the row is load bearing even though it raised no work.
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await LoadAccountAsync(manager.Id)).Should().NotBeNull();
    }

    private const string Password = "plant-floor-2026";

    private async Task<(Guid Id, string Username)> CreateAccountAsync(string role, string createdByRole, Guid? actorId = null)
    {
        var username = "crew-" + Guid.NewGuid().ToString("N")[..12];

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new { username, password = Password, role })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, createdByRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, (actorId ?? Guid.NewGuid()).ToString());

        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (document.RootElement.GetProperty("id").GetGuid(), username);
    }

    /// <summary>
    /// Deactivation, which is the default way to take somebody off the floor.
    /// </summary>
    private async Task<HttpResponseMessage> DeactivateAsync(Guid id, string actorRole, Guid actorId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/users/{id}/deactivate");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, actorId.ToString());

        return await client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> ReactivateAsync(Guid id, string actorRole)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/users/{id}/reactivate");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, Guid.NewGuid().ToString());

        return await client.SendAsync(request);
    }

    /// <summary>
    /// The hard delete, which is only allowed when nothing points at the account.
    /// </summary>
    private async Task<HttpResponseMessage> DeleteAsync(Guid id, string actorRole, Guid actorId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{id}");
        request.Headers.Add(TestAuthHandler.RoleHeader, actorRole);
        request.Headers.Add(TestAuthHandler.UserIdHeader, actorId.ToString());

        return await client.SendAsync(request);
    }

    private async Task GiveTheAccountAWorkOrderAsync(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.WorkOrders.Add(new WorkOrder("Pump vibrating", "Vibration at the bearing", "P-101", userId.ToString()));
        await dbContext.SaveChangesAsync();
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
