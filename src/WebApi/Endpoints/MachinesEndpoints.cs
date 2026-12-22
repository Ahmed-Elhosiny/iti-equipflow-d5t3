using System.Security.Claims;
using EquipFlow.Application.Machines.Commands;
using EquipFlow.Application.Machines.Exceptions;
using EquipFlow.Application.Machines.Queries;
using EquipFlow.Domain.Constants;
using MediatR;

namespace EquipFlow.WebApi.Endpoints;

/// <summary>
/// The machines page: every machine the plant knows about, and the way to add one.
/// </summary>
/// <remarks>
/// Reading is open to every signed-in account, because knowing what machines exist is not privileged.
/// Adding is a Manager or Supervisor action, enforced on the route and again in the handler.
/// </remarks>
public static class MachinesEndpoints
{
    /// <summary>
    /// Maps the machine registry routes.
    /// </summary>
    public static IEndpointRouteBuilder MapMachinesEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/machines", GetMachines)
            .WithName("GetMachines")
            .WithTags("Machines")
            .WithSummary("Every machine the plant knows about")
            .WithDescription(
                "Any signed-in account. Returns the machines added by hand and the machines a ready " +
                "document is filed under, with how many documents each has. source says which it is.")
            .RequireAuthorization()
            .Produces<IReadOnlyList<MachineDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapPost("/api/machines", RegisterMachine)
            .WithName("RegisterMachine")
            .WithTags("Machines")
            .WithSummary("Add a machine to the registry")
            .WithDescription(
                "Manager or Supervisor only. The tag has to look like K-501, because that is the shape " +
                "a question names and the shape the refusal gate reads. A registered machine with no " +
                "documents is refused with 'no documents have been uploaded for it yet' rather than " +
                "as an unknown machine.")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Manager, Roles.Supervisor))
            .Produces<MachineDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetMachines(ISender sender, CancellationToken cancellationToken)
    {
        var machines = await sender.Send(new GetMachinesQuery(), cancellationToken);
        return Results.Ok(machines);
    }

    private static async Task<IResult> RegisterMachine(
        RegisterMachineRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorRole = user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var actorId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        try
        {
            var machine = await sender.Send(
                new RegisterMachineCommand(request.Tag, request.Name, request.Line, request.Type, actorRole, actorId),
                cancellationToken);

            return Results.Created($"/api/machines/{machine.Tag}", machine);
        }
        catch (MachineRegistrationNotAllowedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: exception.Message);
        }
        catch (MachineTagAlreadyRegisteredException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["tag"] = [exception.Message]
            });
        }
    }

    /// <summary>
    /// A machine to add. The tag is required; line and type are optional.
    /// </summary>
    internal sealed record RegisterMachineRequest(
        string? Tag = null,
        string? Name = null,
        string? Line = null,
        string? Type = null);
}
