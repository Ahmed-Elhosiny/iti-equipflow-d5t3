using System.Security.Claims;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace EquipFlow.WebApi.Endpoints;

/// <summary>
/// Maps document search endpoints.
/// </summary>
public static class SearchEndpoints
{
    /// <summary>
    /// Maps the authenticated, role-restricted document search route.
    /// </summary>
    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/search", Search)
            .WithName("SearchDocuments")
            .WithSummary("Search maintenance knowledge base using hybrid retrieval")
            .WithDescription("Executes a hybrid search (dense vector + keyword) across ingested maintenance documents. Supports metadata filtering by equipment, line, type, and version. Returns grounded chunks with citations, or a structured refusal if evidence is insufficient.")
            .WithTags("Search")
            .RequireAuthorization(policy => policy.RequireRole(
                "Technician",
                "Engineer",
                "Supervisor"));

        return endpoints;
    }

    private static async Task<IResult> Search(
        SearchRequest request,
        HttpContext httpContext,
        ISender sender,
        AnswerSummaryWriter summaryWriter,
        CancellationToken cancellationToken)
    {
        var filters = SearchFilters.Create(
            request.EquipmentId,
            request.DocumentType,
            request.ProductionLine,
            request.DocumentVersion);

        var result = await sender.Send(
            new SearchDocumentsQuery(request.QueryText, request.TopK, filters),
            cancellationToken);

        // The summary sits above the quoted passage and never replaces it: a refusal has nothing to
        // summarise, and a summary that cannot be written is simply absent.
        string? summary = null;
        if (!result.IsRefusal && result.Results.Count > 0)
        {
            var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? httpContext.User.FindFirstValue("sub");

            if (!string.IsNullOrWhiteSpace(userId))
            {
                summary = await summaryWriter.SummariseAsync(
                    userId,
                    request.QueryText,
                    result.Results[0].Content,
                    cancellationToken);
            }
        }

        return TypedResults.Ok(new SearchResponse(
            result.Results,
            result.IsRefusal,
            result.RefusalReason,
            result.Kind,
            summary));
    }

    /// <summary>
    /// The search answer as the answer screen receives it: the passages, the refusal if there is
    /// one, and a short summary of the top passage when one could be written.
    /// </summary>
    internal sealed record SearchResponse(
        IReadOnlyList<SearchResult> Results,
        bool IsRefusal,
        string? RefusalReason,
        RefusalKind Kind,
        string? Summary);

    internal sealed record SearchRequest(
        string QueryText,
        int TopK = 10,
        string? EquipmentId = null,
        string? ProductionLine = null,
        string? DocumentType = null,
        string? DocumentVersion = null);
}
