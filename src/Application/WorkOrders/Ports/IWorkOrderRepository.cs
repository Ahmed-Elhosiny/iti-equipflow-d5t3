using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.WorkOrders.Ports;

public interface IWorkOrderRepository
{
    Task<WorkOrder?> GetByIdAsync(Guid workOrderId, CancellationToken cancellationToken = default);
    Task<WorkOrder?> GetByIdNoTrackingAsync(Guid workOrderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkOrder>> GetByUserIdAsync(
        Guid userId,
        WorkOrderStatus? statusFilter = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkOrder>> GetByStatusAsync(
        WorkOrderStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fleet-wide search behind the Manager/Supervisor list: the filters, the page and the total
    /// count of everything the filters match, so a client can page without a second query.
    /// </summary>
    Task<(IReadOnlyList<WorkOrder> Items, int TotalCount)> SearchAsync(
        WorkOrderSearchCriteria criteria,
        CancellationToken cancellationToken = default);
    Task AddAsync(WorkOrder workOrder, CancellationToken cancellationToken = default);
    Task AddSafetyPrerequisiteAsync(SafetyPrerequisite prerequisite, CancellationToken cancellationToken = default);
    Task SaveStateTransitionAsync(WorkOrder workOrder, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkOrder>> GetByEquipmentNameAsync(string equipmentName, CancellationToken cancellationToken = default);
}