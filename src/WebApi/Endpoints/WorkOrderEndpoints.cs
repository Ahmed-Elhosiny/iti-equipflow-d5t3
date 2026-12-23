using System.Globalization;
using System.Security.Claims;
using EquipFlow.Application.Common;
using EquipFlow.Application.WorkOrders;
using EquipFlow.Application.WorkOrders.Commands;
using EquipFlow.Application.WorkOrders.Queries;
using EquipFlow.Domain.Constants;
using EquipFlow.Domain.Enums;
using EquipFlow.WebApi.Middleware;
using MediatR;

namespace EquipFlow.WebApi.Endpoints;

public static class WorkOrderEndpoints
{
    public static IEndpointRouteBuilder MapWorkOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/workorders", Create)
            .WithName("CreateWorkOrder")
            .WithSummary("Create a new draft work order")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole("Technician", "Engineer"))
            .Produces<Guid>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/safety", AddSafetyPrerequisite)
            .WithName("AddSafetyPrerequisite")
            .WithSummary("Add a safety prerequisite to a work order")
            .WithTags("Work Orders")
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        // --- NEW ENDPOINT FOR ISSUE #121 ---
        app.MapPost("/api/workorders/{id:guid}/safety/{pid:guid}/complete", CompleteSafety)
            .WithName("CompleteSafetyPrerequisite")
            .WithSummary("Mark a safety prerequisite as completed")
            .WithTags("Work Orders")
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapGet("/api/workorders/{id:guid}", GetById)
            .WithName("GetWorkOrderById")
            .WithSummary("Get a work order by ID")
            .WithTags("Work Orders")
            .RequireAuthorization()
            .Produces<WorkOrderDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/workorders", GetByUser)
            .WithName("GetWorkOrdersByUser")
            .WithSummary("Get the authenticated user's work orders")
            .WithTags("Work Orders")
            .RequireAuthorization()
            .Produces<IEnumerable<WorkOrderDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/workorders/fleet", GetFleet)
            .WithName("SearchFleetWorkOrders")
            .WithSummary("Search work orders across the whole fleet (Supervisor and Engineer)")
            .WithDescription(
                "Server-side filters and paging over every user's work orders. status filters by lifecycle " +
                "status; equipment matches a case-insensitive fragment of the equipment name or asset " +
                "number; createdBy and decidedBy take a user id or 'me' (decidedBy matches the latest " +
                "decision and any approval action the user recorded, so an order they approved is still " +
                "theirs after a later cancellation); createdFrom and createdTo take yyyy-MM-dd or an ISO " +
                "8601 timestamp, are inclusive, and a date-only createdTo covers the whole day. " +
                "page is 1-based and pageSize is 1-100.")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Supervisor, Roles.Engineer))
            .Produces<PagedResult<WorkOrderDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapGet("/api/workorders/pending-approvals", GetPendingApprovals)
            .WithName("GetPendingWorkOrderApprovals")
            .WithSummary("Get the work orders waiting on this caller's decision")
            .WithDescription(
                "Routed rather than shared: an order an Engineer raised waits on a Supervisor, everything " +
                "else waits on an Engineer, and nobody's own order is in their queue.")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Engineer, Roles.Supervisor))
            .Produces<IEnumerable<WorkOrderDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/submit", Submit)
            .WithName("SubmitWorkOrder")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole("Technician", "Engineer"))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/approve", Approve)
            .WithName("ApproveWorkOrder")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Engineer, Roles.Supervisor))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/reject", Reject)
            .WithName("RejectWorkOrder")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Engineer, Roles.Supervisor))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

                app.MapPost("/api/workorders/{id:guid}/edit-and-approve", EditAndApprove)
            .WithName("EditAndApproveWorkOrder")
            .WithSummary("Edit permitted fields and approve a work order")
            .WithDescription(
                "Engineer only. This is how a technician's draft is corrected before it is approved: " +
                "the fields are written and the order is approved in one step, with the correction " +
                "kept in the audit trail.")
            .WithTags("Work Orders")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Engineer, Roles.Supervisor))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/dispatch", Dispatch)
            .WithName("DispatchWorkOrder")
            .WithTags("Work Orders")
            .RequireAuthorization("Supervisor")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        app.MapPost("/api/workorders/{id:guid}/cancel", Cancel)
            .WithName("CancelWorkOrder")
            .WithSummary("Cancel a work order that is awaiting or past approval")
            .WithDescription(
                "Supervisor only. Allowed from PendingApproval (nobody decided it yet) and Approved " +
                "(decided, not yet dispatched). Draft, Rejected, Dispatched and Cancelled are refused with 409. " +
                "The cancellation is recorded as the latest decision and as a Cancelled approval action, " +
                "keeping the earlier decisions in the audit trail.")
            .WithTags("Work Orders")
            .RequireAuthorization("Supervisor")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return app;
    }

    // --- NEW HANDLER METHOD FOR ISSUE #121 ---
    private static Task<IResult> CompleteSafety(
        Guid id,
        Guid pid,
        CompleteSafetyPrerequisiteRequest? request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new CompleteSafetyPrerequisiteCommand(
                id,
                pid,
                GetUserId(httpContext) ?? string.Empty,
                request?.CompletionNote),
            cancellationToken);

    private static async Task<IResult> AddSafetyPrerequisite(
        Guid id,
        AddSafetyPrerequisiteRequest request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(GetCorrelationId(httpContext)))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Correlation ID Missing");
        }

        var command = new AddSafetyPrerequisiteCommand(
            WorkOrderId: id,
            Description: request.Description,
            IsMandatory: request.IsMandatory,
            SortOrder: request.SortOrder);

        try
        {
            await sender.Send(command, cancellationToken);
            return Results.NoContent();
        }
        catch (WorkOrderNotFoundException exception)
        {
            return Results.NotFound(exception.Message);
        }
        catch (WorkOrderApprovalNotYoursException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Not yours to decide",
                detail: exception.Message);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(exception.Message);
        }
    }

    private static async Task<IResult> Create(
        CreateWorkOrderRequest request,
        ClaimsPrincipal user,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(GetCorrelationId(httpContext)))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Correlation ID Missing");
        }

        var command = new CreateWorkOrderCommand(
            Title: request.Title,
            Symptom: request.Symptom,
            EquipmentName: request.EquipmentName,
            CreatedBy: userId.Value.ToString(),
            EquipmentAssetNumber: request.EquipmentAssetNumber,
            ManualRevision: request.ManualRevision,
            Location: request.Location);

        try
        {
            var workOrderId = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/workorders/{workOrderId}", workOrderId);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(exception.Message);
        }
    }

    private static async Task<IResult> GetById(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        // Extract role to enforce RBAC matrix in the Application layer without leaking HttpContext
        var userRole = user.FindFirstValue(System.Security.Claims.ClaimTypes.Role) ?? "Technician";

        try
        {
            var workOrder = await sender.Send(
                new GetWorkOrderByIdQuery(id, userId.Value.ToString(), userRole),
                cancellationToken);
            return Results.Ok(workOrder);
        }
        catch (WorkOrderNotFoundException exception)
        {
            return Results.NotFound(exception.Message);
        }
        catch (WorkOrderApprovalNotYoursException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Not yours to decide",
                detail: exception.Message);
        }
    }

    private static async Task<IResult> GetByUser(
        ClaimsPrincipal user,
        WorkOrderStatus? status,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        var workOrders = await sender.Send(
            new GetWorkOrdersByUserIdQuery(userId.Value, status),
            cancellationToken);
        return Results.Ok(workOrders);
    }

    private static async Task<IResult> GetPendingApprovals(
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var workOrders = await sender.Send(
            new GetPendingApprovalsQuery(
                user.GetUserId()?.ToString() ?? string.Empty,
                user.FindFirstValue(System.Security.Claims.ClaimTypes.Role) ?? string.Empty),
            cancellationToken);
        return Results.Ok(workOrders);
    }

    private static async Task<IResult> GetFleet(
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken,
        WorkOrderStatus? status = null,
        string? equipment = null,
        string? createdBy = null,
        string? createdFrom = null,
        string? createdTo = null,
        string? decidedBy = null,
        int page = 1,
        int pageSize = WorkOrderSearchLimits.DefaultPageSize)
    {
        var userId = user.GetUserId();
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        DateTimeOffset? createdFromInstant;
        DateTimeOffset? createdToExclusive;

        try
        {
            createdFromInstant = ParseUtcInstant(createdFrom, "createdFrom");
            createdToExclusive = ParseUtcUpperBound(createdTo, "createdTo");
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }

        try
        {
            var results = await sender.Send(
                new SearchWorkOrdersQuery(
                    userId.Value.ToString(),
                    status,
                    equipment,
                    createdBy,
                    createdFromInstant,
                    createdToExclusive,
                    decidedBy,
                    page,
                    pageSize),
                cancellationToken);

            return Results.Ok(results);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }
    }

    private static Task<IResult> Submit(
        Guid id,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new SubmitWorkOrderForApprovalCommand(
                id,
                GetUserId(httpContext) ?? string.Empty,
                GetCorrelationId(httpContext)),
            cancellationToken);

    private static Task<IResult> Approve(
        Guid id,
        WorkOrderDecisionRequest? request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new ReviewWorkOrderCommand(
                id,
                WorkOrderReviewDecision.Approve,
                GetUserId(httpContext) ?? string.Empty,
                request?.Comment,
                GetCorrelationId(httpContext),
                ReviewerRole: GetUserRole(httpContext)),
            cancellationToken);

    private static Task<IResult> Reject(
        Guid id,
        WorkOrderDecisionRequest? request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new ReviewWorkOrderCommand(
                id,
                WorkOrderReviewDecision.Reject,
                GetUserId(httpContext) ?? string.Empty,
                request?.Comment,
                GetCorrelationId(httpContext),
                ReviewerRole: GetUserRole(httpContext)),
            cancellationToken);

        private static Task<IResult> EditAndApprove(
        Guid id,
        WorkOrderEditAndApproveRequest? request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new ReviewWorkOrderCommand(
                id,
                WorkOrderReviewDecision.EditAndApprove,
                GetUserId(httpContext) ?? string.Empty,
                request?.Comment,
                GetCorrelationId(httpContext),
                request?.Title,
                request?.Symptom,
                request?.EquipmentName,
                request?.EquipmentAssetNumber,
                request?.ManualRevision,
                request?.Location,
                GetUserRole(httpContext)),
            cancellationToken);
    private static Task<IResult> Dispatch(
        Guid id,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new DispatchWorkOrderCommand(
                id,
                GetUserId(httpContext) ?? string.Empty,
                GetCorrelationId(httpContext)),
            cancellationToken);

    private static Task<IResult> Cancel(
        Guid id,
        WorkOrderCancelRequest? request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken) =>
        ExecuteTransition(
            httpContext,
            sender,
            new CancelWorkOrderCommand(
                id,
                GetUserId(httpContext) ?? string.Empty,
                request?.Comment,
                GetCorrelationId(httpContext)),
            cancellationToken);

    private static async Task<IResult> ExecuteTransition<TCommand>(
        HttpContext httpContext,
        ISender sender,
        TCommand command,
        CancellationToken cancellationToken)
        where TCommand : notnull, IRequest
    {
        if (string.IsNullOrWhiteSpace(GetUserId(httpContext)))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(GetCorrelationId(httpContext)))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Correlation ID Missing");
        }

        try
        {
            await sender.Send(command, cancellationToken);
            return Results.NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return Results.NotFound(exception.Message);
        }
        catch (WorkOrderNotFoundException exception)
        {
            return Results.NotFound(exception.Message);
        }
        catch (WorkOrderApprovalNotYoursException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Not yours to decide",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(exception.Message);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }
    }

    private static string? GetUserId(HttpContext httpContext) =>
        httpContext.User.GetUserId()?.ToString();

    private static string? GetUserRole(HttpContext httpContext) =>
        httpContext.User.FindFirstValue(System.Security.Claims.ClaimTypes.Role);

    private static string? GetCorrelationId(HttpContext httpContext) =>
        httpContext.Items[CorrelationIdMiddleware.ItemKey]?.ToString();

    /// <summary>
    /// Parses a lower date bound. A date with no time (yyyy-MM-dd) means midnight UTC that day; a
    /// timestamp keeps its own offset and is normalised to UTC. A bare date is read as UTC rather
    /// than as the server's local zone so the same request filters the same rows everywhere.
    /// </summary>
    private static DateTimeOffset? ParseUtcInstant(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();

        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
        {
            return new DateTimeOffset(dateOnly.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        if (DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var instant))
        {
            return instant;
        }

        throw new ArgumentException(
            $"{parameterName} must be a date (yyyy-MM-dd) or an ISO 8601 timestamp.",
            parameterName);
    }

    /// <summary>
    /// Parses an upper date bound into the exclusive instant the query compares against, so the bound
    /// is inclusive for the caller: a date-only value covers that whole day, and a timestamp covers
    /// the instant itself.
    /// </summary>
    private static DateTimeOffset? ParseUtcUpperBound(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();

        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
        {
            return new DateTimeOffset(dateOnly.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        }

        var instant = ParseUtcInstant(text, parameterName);
        return instant?.AddTicks(1);
    }

    private sealed record WorkOrderDecisionRequest(string? Comment = null);

    private sealed record WorkOrderCancelRequest(string? Comment = null);
        private sealed record WorkOrderEditAndApproveRequest(
        string? Comment = null,
        string? Title = null,
        string? Symptom = null,
        string? EquipmentName = null,
        string? EquipmentAssetNumber = null,
        string? ManualRevision = null,
        string? Location = null);
    
    private sealed record CreateWorkOrderRequest(
        string Title,
        string Symptom,
        string EquipmentName,
        string? EquipmentAssetNumber = null,
        string? ManualRevision = null,
        string? Location = null);

    private sealed record AddSafetyPrerequisiteRequest(
        string Description,
        bool IsMandatory,
        int SortOrder);

    // --- NEW REQUEST DTO FOR ISSUE #121 ---
    private sealed record CompleteSafetyPrerequisiteRequest(string? CompletionNote = null);
}

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}