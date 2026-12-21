using System.Security.Claims;
using System.Text.RegularExpressions;
using EquipFlow.Application.Users.Commands;
using EquipFlow.Application.Users.Exceptions;
using EquipFlow.Application.Users.Queries;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.WebApi.Endpoints;

/// <summary>
/// Maps the account routes. Accounts are only ever created by a Manager or a Supervisor who is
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
                "Manager or Supervisor only. A Manager may create Technician, Engineer and Manager accounts; " +
                "only a Supervisor may create another Supervisor.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager, Roles.Supervisor))
            .Produces<CreateUserResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/users", GetUsers)
            .WithName("GetUsers")
            .WithTags("Users")
            .WithSummary("List the accounts a manager or supervisor can see")
            .WithDescription(
                "Manager or Supervisor only. Returns id, username, role and whether the account is " +
                "active. Read only: there is no route that edits, deactivates or deletes an account.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager, Roles.Supervisor))
            .Produces<IReadOnlyList<UserAccountDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        app.MapDelete("/api/users/{id:guid}", DeactivateUser)
            .WithName("DeactivateUser")
            .WithTags("Users")
            .WithSummary("Delete an account by deactivating it")
            .WithDescription(
                "Manager or Supervisor only. Deleting deactivates the account: it can no longer sign " +
                "in, a token it already holds stops working, and it leaves the crew list. Nothing is " +
                "removed, so the documents, work orders and spend it is named on stay attributed to " +
                "it. A Manager may delete anyone except themselves; a Supervisor may delete an " +
                "Engineer or a Technician; nobody may delete themselves.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager, Roles.Supervisor))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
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
            && !string.Equals(actorRole, Roles.Supervisor, StringComparison.Ordinal))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Supervisor account",
                detail: "Only a supervisor can create a supervisor account.");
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
                title: "Username already taken",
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
