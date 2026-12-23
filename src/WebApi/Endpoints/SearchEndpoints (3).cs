using System.Security.Claims;
using System.Text.Json;
using EquipFlow.Application.Conversations;
using EquipFlow.Application.Conversations.Commands;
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

        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.User.FindFirstValue("sub");

        // The summary sits above the quoted passage and never replaces it: a refusal has nothing to
        // summarise, and a summary that cannot be written is simply absent.
        string? summary = null;
        if (!result.IsRefusal && result.Results.Count > 0 && !string.IsNullOrWhiteSpace(userId))
        {
            summary = await summaryWriter.SummariseAsync(
                userId,
                request.QueryText,
                result.Results[0].Content,
                cancellationToken);
        }

        // History is written only when the caller asks for it. The answer screen does, because a
        // question asked there is a conversation. The diagnose screen reads passages through this
        // same route and the evaluation harness runs the golden set through it, so both leave
        // nothing behind: a history that fills with passage lookups is a history nobody reads.
        Guid? conversationId = null;
        if (request.RecordHistory
            && !result.IsRefusal
            && result.Results.Count > 0
            && !string.IsNullOrWhiteSpace(userId))
        {
            conversationId = await sender.Send(
                new StartConversationCommand(userId, ConversationTitle.From(request.QueryText)),
                cancellationToken);

            // The answer on this screen is the passage itself, so that is what the conversation
            // keeps, with the citation it was shown under.
            var top = result.Results[0];
            var metadata = JsonSerializer.Serialize(
                new
                {
                    citations = new[]
                    {
                        new
                        {
                            documentTitle = top.Citation.DocumentTitle,
                            section = top.Citation.Section,
                            page = top.Citation.Page
                        }
                    },
                    isRefusal = false,
                    refusalReason = (string?)null
                },
                JsonSerializerOptions.Web);

            await sender.Send(
                new AppendConversationMessageCommand(
                    conversationId.Value,
                    userId,
                    "user",
                    request.QueryText),
                cancellationToken);
            await sender.Send(
                new AppendConversationMessageCommand(
                    conversationId.Value,
                    userId,
                    "assistant",
                    top.Content,
                    metadata),
                cancellationToken);
        }

        return TypedResults.Ok(new SearchResponse(
            result.Results,
            result.IsRefusal,
            result.RefusalReason,
            result.Kind,
            summary,
            conversationId));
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
        string? Summary,
        Guid? ConversationId = null);

    /// <summary>
    /// A search. <paramref name="RecordHistory"/> is false unless the caller is the answer screen:
    /// the question and the quoted passage are written into the caller's conversation history only
    /// when it is set.
    /// </summary>
    internal sealed record SearchRequest(
        string QueryText,
        int TopK = 10,
        string? EquipmentId = null,
        string? ProductionLine = null,
        string? DocumentType = null,
        string? DocumentVersion = null,
        bool RecordHistory = false);
}
