using System.Security.Claims;
using System.Text.RegularExpressions;
using EquipFlow.Application.Users.Commands;
using EquipFlow.Application.Users.Exceptions;
using EquipFlow.Application.Users.Queries;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.WebApi.Endpoints;

/// <summary>
/// Maps the account routes. Accounts are only ever created by a Manager who is
/// already signed in; there is no public sign-up path, and the only other route reads the list.
/// </summary>
public static class UsersEndpoints
{
    /// <summary>
    /// Usernames are stored as typed and compared without regard to case, so the rule here is
    /// the one the unique index on the column can actually enforce: a plain identifier.
    /// </summary>
    private static readonly Regex UsernamePattern = new(
        "^[A-Za-z0-9._-]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Maps the authenticated, role-restricted account creation route.
    /// </summary>
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/users", CreateUser)
            .WithName("CreateUser")
            .WithTags("Users")
            .WithSummary("Create an account for a technician, engineer, manager or supervisor")
            .WithDescription(
                "Manager only. A Manager may create Technician, Engineer, Manager and Supervisor accounts.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager))
            .Produces<CreateUserResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/users", GetUsers)
            .WithName("GetUsers")
            .WithTags("Users")
            .WithSummary("List the accounts a manager can see")
            .WithDescription(
                "Manager only. Returns id, username, role and whether the account is active, with " +
                "active accounts first. Read only.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager))
            .Produces<IReadOnlyList<UserAccountDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        app.MapPost("/api/users/{id:guid}/deactivate", DeactivateUser)
            .WithName("DeactivateUser")
            .WithTags("Users")
            .WithSummary("Take an account out of service, reversibly")
            .WithDescription(
                "Manager only, and the default way to remove somebody. The account can no longer " +
                "sign in, a token it already holds stops working, and it stays on the crew list " +
                "marked inactive. Nothing is removed, so the work orders, approvals and spend it is " +
                "named on stay attributed to it, and its username stays reserved. Reactivate brings " +
                "it back.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapPost("/api/users/{id:guid}/reactivate", ReactivateUser)
            .WithName("ReactivateUser")
            .WithTags("Users")
            .WithSummary("Put a deactivated account back into service")
            .WithDescription(
                "Manager only. The account can sign in again and leaves the inactive mark on the " +
                "crew list. Reactivating an account that is already active changes nothing.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapDelete("/api/users/{id:guid}", DeleteUser)
            .WithName("DeleteUser")
            .WithTags("Users")
            .WithSummary("Delete an account outright, when nothing points at it")
            .WithDescription(
                "Manager only. Refused with 409 when anything at all is attached to the account: work " +
                "orders it raised or decided, approval actions, runs, spend rows, conversations, " +
                "machines it registered, or logins it created. The refusal names the counts, because " +
                "the ids that point at an account carry no foreign key and a delete would orphan them " +
                "silently. Deactivate instead, which keeps the row and the attribution. A manager " +
                "cannot delete their own account.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> ReactivateUser(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorRole = user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            await sender.Send(new ReactivateUserCommand(id, actorRole), cancellationToken);
            return Results.NoContent();
        }
        catch (UserNotFoundException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No account has that id.");
        }
        catch (UserDeletionNotAllowedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: exception.Message);
        }
    }

    private static async Task<IResult> DeleteUser(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorId = user.GetUserId();
        if (!actorId.HasValue)
        {
            return Results.Unauthorized();
        }

        var actorRole = user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            await sender.Send(new DeleteUserCommand(id, actorId.Value, actorRole), cancellationToken);
            return Results.NoContent();
        }
        catch (UserNotFoundException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No account has that id.");
        }
        catch (UserHasHistoryException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "That account still has work attached",
                detail: exception.Message);
        }
        catch (UserDeletionNotAllowedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: exception.Message);
        }
    }

    private static async Task<IResult> DeactivateUser(
        Guid id,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorId = user.GetUserId();
        if (!actorId.HasValue)
        {
            return Results.Unauthorized();
        }

        var actorRole = user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            await sender.Send(
                new DeactivateUserCommand(id, actorId.Value, actorRole),
                cancellationToken);

            return Results.NoContent();
        }
        catch (UserNotFoundException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No account has that id.");
        }
        catch (UserDeletionNotAllowedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: exception.Message);
        }
    }

    private static async Task<IResult> GetUsers(ISender sender, CancellationToken cancellationToken)
    {
        var accounts = await sender.Send(new GetUsersQuery(), cancellationToken);
        return Results.Ok(accounts);
    }

    private static async Task<IResult> CreateUser(
        CreateUserRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorId = user.GetUserId();
        if (!actorId.HasValue)
        {
            return Results.Unauthorized();
        }

        var actorRole = user.FindFirstValue(ClaimTypes.Role);

        var username = (request.Username ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;
        var requestedRole = Roles.Canonical(request.Role);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (username.Length == 0)
        {
            errors["username"] = ["Enter a username."];
        }
        else if (username.Length < 3)
        {
            errors["username"] = ["Use at least 3 characters."];
        }
        else if (username.Length > 100)
        {
            errors["username"] = ["Use at most 100 characters."];
        }
        else if (!UsernamePattern.IsMatch(username))
        {
            errors["username"] = ["Use letters, numbers, dots, dashes or underscores only."];
        }

        if (password.Length == 0)
        {
            errors["password"] = ["Enter a password."];
        }
        else if (password.Length < 8)
        {
            errors["password"] = ["Use at least 8 characters."];
        }
        else if (password.Length > 128)
        {
            errors["password"] = ["Use at most 128 characters."];
        }
        else if (string.Equals(password, username, StringComparison.OrdinalIgnoreCase))
        {
            errors["password"] = ["The password cannot be the same as the username."];
        }

        if (requestedRole is null)
        {
            errors["role"] = ["Choose Technician, Engineer, Manager or Supervisor."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (string.Equals(requestedRole, Roles.Supervisor, StringComparison.Ordinal)
            && !string.Equals(actorRole, Roles.Manager, StringComparison.Ordinal))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Supervisor account",
                detail: "Only a manager can create a supervisor account.");
        }

        try
        {
            var result = await sender.Send(
                new CreateUserCommand(username, password, requestedRole!, actorId.Value.ToString()),
                cancellationToken);

            return Results.Created(
                $"/api/users/{result.Id}",
                new CreateUserResponse(result.Id, result.Username, result.Role));
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Username cannot be used",
                detail: exception.Message);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(exception.Message);
        }
    }

    private sealed record CreateUserRequest(string? Username, string? Password, string? Role);
}

/// <summary>
/// The account as the caller may see it: identity and role, never the password or its hash.
/// </summary>
/// <param name="Id">Identifier of the created account.</param>
/// <param name="Username">Username exactly as it was stored.</param>
/// <param name="Role">Role the account was created with.</param>
public sealed record CreateUserResponse(Guid Id, string Username, string Role);
