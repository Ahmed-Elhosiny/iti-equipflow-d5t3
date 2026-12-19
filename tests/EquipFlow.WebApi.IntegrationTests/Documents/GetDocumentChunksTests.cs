using System.Net;
using System.Net.Http.Json;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Documents;

/// <summary>
/// The manuals screen opens a document and reads it, so a citation like "section 6, page 7" can be
/// checked against the source.
/// </summary>
public sealed class GetDocumentChunksTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public GetDocumentChunksTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetDocumentChunks_ReturnsTheChunksInReadingOrder()
    {
        var documentId = await SeedDocumentAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/documents/{documentId}/chunks");
        request.Headers.Add(TestAuthHandler.RoleHeader, "Technician");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var chunks = await response.Content.ReadFromJsonAsync<List<ChunkResponse>>();
        chunks.Should().NotBeNull();
        chunks!.Select(chunk => chunk.Section).Should().Equal(
            ["1. Scope", "6. Installation", "10. Post-installation checks"]);
        chunks.Select(chunk => chunk.Page).Should().Equal([1, 7, 9]);
        chunks[1].Content.Should().Contain("45 Nm");
        chunks.Should().OnlyContain(chunk => chunk.Id != Guid.Empty);
    }

    [Fact]
    public async Task GetDocumentChunks_ForAnUnknownDocument_Returns404()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/documents/{Guid.NewGuid()}/chunks");
        request.Headers.Add(TestAuthHandler.RoleHeader, "Technician");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetDocumentChunks_WithoutAuthentication_Returns401()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/documents/{Guid.NewGuid()}/chunks");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<Guid> SeedDocumentAsync()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();

        var document = new Document(
            "P-101 Mechanical Seal Replacement Procedure " + Guid.NewGuid().ToString("N")[..8],
            DocumentType.EquipmentManual,
            new DocumentMetadata("OEM", "General", 1, "1.6", "pdf"));

        document.AddChunk(NewChunk(document.Id, "10. Post-installation checks", 9, "Leak check after one hour."));
        document.AddChunk(NewChunk(document.Id, "1. Scope", 1, "This procedure covers the single mechanical seal."));
        document.AddChunk(NewChunk(document.Id, "6. Installation", 7, "Tighten the M10 nuts to 45 Nm."));
        document.MarkAsReady();

        context.Documents.Add(document);
        await context.SaveChangesAsync();
        return document.Id;
    }

    private static DocumentChunk NewChunk(Guid documentId, string section, int page, string content) =>
        new(
            documentId,
            content,
            new DocumentMetadata("OEM", section, page, "1.6", "pdf"),
            content.Split(' ').Length);

    private sealed record ChunkResponse(Guid Id, string Section, int? Page, string Content);
}
