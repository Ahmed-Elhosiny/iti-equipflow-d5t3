using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Machines.Commands;
using EquipFlow.Application.Machines.Exceptions;
using EquipFlow.Domain.Constants;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// The machines page: everyone can read it, a Manager or Supervisor can add to it, and what is added
/// is what the refusal path uses to tell "no documents yet" from "unknown machine".
/// </summary>
public sealed class MachinesEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public MachinesEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Manager)]
    [InlineData(Roles.Supervisor)]
    public async Task GetMachines_IsReadableByEveryRole(string role)
    {
        using var request = Request(HttpMethod.Get, "/api/machines", role);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetMachines_WithoutAuthentication_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/machines");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMachines_AfterAddingOne_ListsItAsRegistered()
    {
        var tag = UniqueTag();

        using var post = Request(HttpMethod.Post, "/api/machines", Roles.Manager);
        post.Content = JsonContent.Create(new { tag, name = "Standby compressor" });
        using var postResponse = await client.SendAsync(post);
        postResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var machines = await ReadMachinesAsync();

        machines.Should().Contain(machine =>
            machine.GetProperty("tag").GetString() == tag &&
            machine.GetProperty("source").GetString() == "registered");
    }

    [Theory]
    [InlineData(Roles.Manager)]
    [InlineData(Roles.Supervisor)]
    public async Task PostMachines_AsAManagerOrSupervisor_AddsItAndTheListShowsIt(string role)
    {
        var tag = UniqueTag();

        using var post = Request(HttpMethod.Post, "/api/machines", role);
        post.Content = JsonContent.Create(new
        {
            tag,
            name = "Cooling water pump",
            line = "Line-2",
            type = "Pump"
        });

        using var response = await client.SendAsync(post);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var machines = await ReadMachinesAsync();
        var added = machines.Single(machine => machine.GetProperty("tag").GetString() == tag);
        added.GetProperty("name").GetString().Should().Be("Cooling water pump");
        added.GetProperty("line").GetString().Should().Be("Line-2");
        added.GetProperty("type").GetString().Should().Be("Pump");
        added.GetProperty("documentCount").GetInt32().Should().Be(0);
        added.GetProperty("source").GetString().Should().Be("registered");
    }

    [Theory]
    [InlineData(Roles.Technician)]
    [InlineData(Roles.Engineer)]
    public async Task PostMachines_WhenTheCallerMayNotAddOne_Returns403(string role)
    {
        using var post = Request(HttpMethod.Post, "/api/machines", role);
        post.Content = JsonContent.Create(new { tag = UniqueTag(), name = "Something" });

        using var response = await client.SendAsync(post);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PostMachines_WithATagThatIsNotATagShape_Returns400()
    {
        using var post = Request(HttpMethod.Post, "/api/machines", Roles.Manager);
        post.Content = JsonContent.Create(new { tag = "cooling pump", name = "Cooling water pump" });

        using var response = await client.SendAsync(post);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostMachines_TwiceForTheSameTag_Returns409()
    {
        var tag = UniqueTag();

        using var first = Request(HttpMethod.Post, "/api/machines", Roles.Manager);
        first.Content = JsonContent.Create(new { tag, name = "First name" });
        using var firstResponse = await client.SendAsync(first);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        using var second = Request(HttpMethod.Post, "/api/machines", Roles.Manager);
        second.Content = JsonContent.Create(new { tag, name = "Second name" });
        using var secondResponse = await client.SendAsync(second);

        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task TheHandlerRefusesARoleTheRouteWouldAlsoRefuse()
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider
            .GetRequiredService<EquipFlow.Application.Ports.IEquipmentRepository>();
        var handler = new RegisterMachineCommandHandler(repository);

        var act = () => handler.Handle(
            new RegisterMachineCommand(UniqueTag(), "Something", null, null, Roles.Technician, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<MachineRegistrationNotAllowedException>();
    }

    private static string UniqueTag()
    {
        // K-501 shape: one to three letters, a dash, two to four digits.
        var digits = Random.Shared.Next(100, 9999);
        return $"K-{digits}";
    }

    private async Task<List<JsonElement>> ReadMachinesAsync()
    {
        using var request = Request(HttpMethod.Get, "/api/machines", Roles.Technician);
        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.EnumerateArray().Select(entry => entry.Clone()).ToList();
    }

    private static HttpRequestMessage Request(HttpMethod method, string path, string role)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, Guid.NewGuid().ToString());
        return request;
    }
}
