using System.Net;
using EquipFlow.Domain.Constants;
using FluentAssertions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// Adding a manual to the corpus is the supervisor's job: he is the one who files what the crew
/// reads, and deleting one is the same job. The manager keeps no part of the corpus, and the crew
/// cannot change what they are given to work from.
/// </summary>
public sealed class DocumentsEndpointTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid ActorId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004");

    private readonly HttpClient client;

    public DocumentsEndpointTests(EquipFlowWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Upload_AsSupervisor_PassesTheRoleGate()
    {
        using var request = Request(HttpMethod.Post, "/api/documents", Roles.Supervisor);

        using var response = await client.SendAsync(request);

        // No file travels with this request, so it is refused as malformed. What matters here is
        // that the refusal is not about the role.
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(Roles.Manager)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Technician)]
    public async Task Upload_WhenTheCallerDoesNotAddManuals_Returns403(string role)
    {
        using var request = Request(HttpMethod.Post, "/api/documents", role);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_AsSupervisor_PassesTheRoleGate()
    {
        using var request = Request(HttpMethod.Delete, $"/api/documents/{Guid.NewGuid()}", Roles.Supervisor);

        using var response = await client.SendAsync(request);

        // No such document, so 404; a role refusal would be 403.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(Roles.Manager)]
    [InlineData(Roles.Engineer)]
    [InlineData(Roles.Technician)]
    public async Task Delete_WhenTheCallerDoesNotManageTheCorpus_Returns403(string role)
    {
        using var request = Request(HttpMethod.Delete, $"/api/documents/{Guid.NewGuid()}", role);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, string role)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, ActorId.ToString());
        return request;
    }
}
