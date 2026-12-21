using EquipFlow.Application.Budget.Commands;
using EquipFlow.Application.Budget.Exceptions;
using EquipFlow.Application.Budget.Queries;
using EquipFlow.Application.CostGovernor.Queries;
using MediatR;

namespace EquipFlow.WebApi.Endpoints;

/// <summary>
/// Maps the Cost Governor budget endpoints.
/// </summary>
public static class CostGovernorEndpoints
{
    /// <summary>
    /// Maps authenticated budget routes.
    /// </summary>
    public static IEndpointRouteBuilder MapCostGovernorEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/budget/me", GetMyBudget)
            .WithName("GetMyBudget")
            .WithSummary("Retrieves the current budget status for the authenticated user.")
            .RequireAuthorization();

        endpoints.MapGet("/api/budgets/me", GetMyBudget)
            .WithName("GetMyBudgetLegacy")
            .WithSummary("Get the authenticated user's budget")
            .RequireAuthorization();

        endpoints.MapGet("/api/budgets", GetAllBudgets)
            .WithName("GetAllBudgets")
            .WithSummary("Get all user budgets")
            .RequireAuthorization(policy => policy.RequireRole("Manager", "Supervisor"));

        endpoints.MapGet("/api/cost/spend", GetMySpend)
            .WithName("GetMySpend")
            .WithSummary("Get the authenticated user's spend history")
            .RequireAuthorization();

        // FIXED: Extracted to static methods to resolve lambda return type inference errors
        endpoints.MapPost("/api/budgets/me/increase-request", RequestBudgetIncrease)
            .WithName("RequestBudgetIncrease")
            .WithSummary("Ask for a higher allowance (Engineer and Technician only)")
            .WithDescription(
                "A Manager or a Supervisor sets a limit outright through PUT /api/budgets/{userId} " +
                "and so cannot ask for one, which would otherwise let them approve their own ask.")
            .RequireAuthorization(policy => policy.RequireRole("Engineer", "Technician"));

        endpoints.MapGet("/api/budgets/me/increase-requests", GetMyBudgetIncreaseRequests)
            .WithName("GetMyBudgetIncreaseRequests")
            .RequireAuthorization();

        endpoints.MapPost("/api/budgets/increase-requests/{id}/review", ReviewBudgetRequest)
            .WithName("ReviewBudgetRequest")
            .RequireAuthorization(policy => policy.RequireRole("Supervisor", "Manager"));

        endpoints.MapPut("/api/budgets/{userId:guid}", SetUserBudget)
            .WithName("SetUserBudget")
            .WithSummary("Set a user's budget limit to an absolute amount (Manager/Supervisor only)")
            .WithDescription(
                "Sets the limit, creating the budget if the user has none. It may be set above or " +
                "below what the user has already spent; setting it below makes the next ask refused " +
                "with 402 until the limit is raised or the period resets. Consumed spend is not " +
                "rewritten.")
            .RequireAuthorization(policy => policy.RequireRole("Manager", "Supervisor"))
            .Produces<UserBudgetDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        endpoints.MapGet("/api/budgets/increase-requests/pending", GetPendingBudgetRequests)
            .WithName("GetPendingBudgetRequests")
            .WithSummary("Get all pending budget increase requests (Supervisor/Manager only)")
            .RequireAuthorization(policy => policy.RequireRole("Supervisor", "Manager"));

        return endpoints;
    }

    private static async Task<IResult> GetMyBudget(
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = httpContext.User.GetUserId();
        if (!userId.HasValue) return TypedResults.Unauthorized();

        try
        {
            var budget = await sender.Send(new GetMyBudgetQuery(userId.Value), cancellationToken);
            return budget is null ? TypedResults.NotFound() : TypedResults.Ok(budget);
        }
        catch (InvalidOperationException)
        {
            return TypedResults.NotFound();
        }
    }

    private static async Task<IResult> GetAllBudgets(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var budgets = await sender.Send(new GetAllBudgetsQuery(), cancellationToken);
        return TypedResults.Ok(budgets);
    }

    private static async Task<IResult> GetMySpend(
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = httpContext.User.GetUserId();
        if (!userId.HasValue) return TypedResults.Unauthorized();

        var spendHistory = await sender.Send(new GetMySpendQuery(userId.Value), cancellationToken);
        return TypedResults.Ok(spendHistory);
    }

    /// <summary>
    /// Creates a new budget increase request for the authenticated user.
    /// </summary>
    private static async Task<IResult> RequestBudgetIncrease(
        HttpContext httpContext,
        RequestBudgetIncreaseRequest req,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = httpContext.User.GetUserId();
        if (!userId.HasValue) return TypedResults.Unauthorized();
        
        var id = await sender.Send(new RequestBudgetIncreaseCommand(userId.Value, req.Amount, req.Reason), cancellationToken);
        return TypedResults.Ok(new { RequestId = id });
    }

    private static async Task<IResult> GetMyBudgetIncreaseRequests(
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var userId = httpContext.User.GetUserId();
        if (!userId.HasValue) return TypedResults.Unauthorized();

        var requests = await sender.Send(
            new GetMyBudgetIncreaseRequestsQuery(userId.Value),
            cancellationToken);
        return TypedResults.Ok(requests);
    }
    
    /// <summary>
    /// Retrieves all pending budget increase requests for supervisor review.
    /// </summary>
    private static async Task<IResult> GetPendingBudgetRequests(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var requests = await sender.Send(new GetPendingBudgetRequestsQuery(), cancellationToken);
        return TypedResults.Ok(requests);
    }
    /// <summary>
    /// Reviews (approves or rejects) a pending budget increase request.
    /// </summary>
    private static async Task<IResult> ReviewBudgetRequest(
        Guid id,
        HttpContext httpContext,
        ReviewBudgetRequestRequest req,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var reviewerId = httpContext.User.GetUserId();
        if (!reviewerId.HasValue) return TypedResults.Unauthorized();

        bool success;
        try
        {
            success = await sender.Send(
                new ReviewBudgetRequestCommand(id, reviewerId.Value, req.IsApproved),
                cancellationToken);
        }
        catch (BudgetRequestSelfReviewException)
        {
            return TypedResults.Problem(
                title: "You cannot review your own request.",
                detail: "A budget increase request has to be reviewed by someone else.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        return success ? TypedResults.Ok() : TypedResults.NotFound();
    }

    /// <summary>
    /// Sets a user's budget limit. The role rule is on the route; this validates the amount.
    /// </summary>
    private static async Task<IResult> SetUserBudget(
        Guid userId,
        SetUserBudgetRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        try
        {
            var budget = await sender.Send(
                new SetUserBudgetCommand(userId, request.LimitAmount),
                cancellationToken);

            return budget is null ? TypedResults.NotFound() : TypedResults.Ok(budget);
        }
        catch (ArgumentException exception)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["limitAmount"] = [exception.Message]
            });
        }
    }

    private sealed record SetUserBudgetRequest(decimal LimitAmount);
    private sealed record RequestBudgetIncreaseRequest(decimal Amount, string Reason);
    private sealed record ReviewBudgetRequestRequest(bool IsApproved);
}