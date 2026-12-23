using EquipFlow.Application.Ports;
using EquipFlow.Application.WorkOrders.Ports;
using EquipFlow.Application.Common;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using MediatR;

namespace EquipFlow.Application.WorkOrders.Queries;

public sealed record GetWorkOrderByIdQuery(Guid WorkOrderId, string RequestingUserId, string RequestingUserRole) : IRequest<WorkOrderDto>;

public sealed class GetWorkOrderByIdQueryHandler(IWorkOrderRepository repository, IUserRepository users)
    : IRequestHandler<GetWorkOrderByIdQuery, WorkOrderDto>
{
    public async Task<WorkOrderDto> Handle(
        GetWorkOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        var workOrder = await repository.GetByIdAsync(request.WorkOrderId, cancellationToken)
            ?? throw new WorkOrderNotFoundException(request.WorkOrderId);

        // Object-level authorization: Fail closed with 404 to prevent resource enumeration.
        // Exempt Supervisors and Managers who require fleet-wide visibility for approval and oversight (RBAC Matrix).
        // The supervisor runs the crew and the engineer signs off its work, so both read every
        // order. A technician only reads his own.
        var isFleetRole = string.Equals(request.RequestingUserRole, "Supervisor", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(request.RequestingUserRole, "Engineer", StringComparison.OrdinalIgnoreCase);

        var isAuthor = string.Equals(workOrder.CreatedBy, request.RequestingUserId, StringComparison.OrdinalIgnoreCase);

        // A draft is visible to the person writing it and to nobody else, so fleet visibility does
        // not open someone else's unfinished work.
        if (workOrder.Status == EquipFlow.Domain.Enums.WorkOrderStatus.Draft && !isAuthor)
        {
            throw new WorkOrderNotFoundException(request.WorkOrderId);
        }

        if (!isFleetRole && !isAuthor)
        {
            throw new WorkOrderNotFoundException(request.WorkOrderId);
        }

        var names = await CreatorNames.ResolveAsync(users, [workOrder], cancellationToken);
        return WorkOrderDto.FromDomain(
            workOrder,
            CreatorNames.NameOf(names, workOrder.CreatedBy),
            CreatorNames.RoleOf(names, workOrder.CreatedBy),
            id => CreatorNames.NameOf(names, id));
    }
}

/// <summary>
/// One safety step on a work order.
/// </summary>
/// <param name="CompletedByUsername">
/// The username of the account that completed the step, or null when the id no longer resolves.
/// Same rule as the decision history: a name the API can resolve, never a made-up one.
/// </param>
public sealed record SafetyPrerequisiteDto(
    Guid Id,
    string Description,
    bool IsMandatory,
    int SortOrder,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? CompletedBy,
    string? CompletionNote,
    string? CompletedByUsername = null);

/// <summary>
/// One entry in a work order's decision history.
/// </summary>
/// <param name="ActorUsername">
/// The username of the account that acted, or null when the id no longer resolves to an account.
/// Null is the honest answer for a deleted login: the screen must not invent a person, and it must
/// not print a generic phrase either, because "Plant team member" reads as a real person's name.
/// </param>
public sealed record ApprovalActionDto(
    Guid Id,
    ApprovalActionType ActionType,
    string ActorUserId,
    string? ActorUsername,
    string? Comment,
    DateTimeOffset OccurredAtUtc);

public sealed record WorkOrderDto(
    Guid Id,
    string Title,
    string Symptom,
    string EquipmentName,
    string? EquipmentAssetNumber,
    string? ManualRevision,
    string? Location,
    WorkOrderStatus Status,
    string CreatedBy,
    string? CreatedByUsername,
    string? CreatedByRole,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string? DecisionBy,
    DateTimeOffset? DecisionAtUtc,
    string? DecisionComment,
    IReadOnlyCollection<SafetyPrerequisiteDto> SafetyPrerequisites,
    IReadOnlyCollection<ApprovalActionDto> ApprovalActions)
{
    /// <summary>
    /// Builds the row. The username is passed in rather than looked up here, because a list of rows
    /// resolves every name in one query and this mapper cannot.
    /// </summary>
    /// <param name="workOrder">The order to map.</param>
    /// <param name="createdByRole">
    /// The raiser's role, which decides who approves: an Engineer's order goes to the Supervisor.
    /// </param>
    /// <param name="createdByUsername">
    /// The account's username, or null when the id no longer resolves to an account. Null is the
    /// honest answer for a deleted login: the screen must not invent a person.
    /// </param>
    public static WorkOrderDto FromDomain(
        WorkOrder workOrder,
        string? createdByUsername = null,
        string? createdByRole = null,
        Func<string, string?>? actorName = null) => new(
        workOrder.Id,
        workOrder.Title,
        workOrder.Symptom,
        workOrder.EquipmentName,
        workOrder.EquipmentAssetNumber,
        workOrder.ManualRevision,
        workOrder.Location,
        workOrder.Status,
        workOrder.CreatedBy,
        createdByUsername,
        createdByRole,
        workOrder.CreatedAtUtc,
        workOrder.UpdatedAtUtc,
        workOrder.DecisionBy,
        workOrder.DecisionAtUtc,
        workOrder.DecisionComment,
        workOrder.SafetyPrerequisites.Select(sp => new SafetyPrerequisiteDto(
            sp.Id,
            sp.Description,
            sp.IsMandatory,
            sp.SortOrder,
            sp.CreatedAtUtc,
            sp.CompletedAtUtc,
            sp.CompletedBy,
            sp.CompletionNote,
            sp.CompletedBy is null ? null : actorName?.Invoke(sp.CompletedBy))).ToList(),
        workOrder.ApprovalActions.Select(aa => new ApprovalActionDto(
            aa.Id,
            aa.ActionType,
            aa.ActorUserId,
            actorName?.Invoke(aa.ActorUserId),
            aa.Comment,
            aa.OccurredAtUtc)).ToList());
}