using EquipFlow.Domain.Enums;

namespace EquipFlow.Domain.Entities;

public class WorkOrder
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Symptom { get; private set; }
    public string EquipmentName { get; private set; }
    public string? EquipmentAssetNumber { get; private set; }
    public string? ManualRevision { get; private set; }
    public string? Location { get; private set; }
    public WorkOrderStatus Status { get; private set; }
    public string CreatedBy { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string? DecisionBy { get; private set; }
    public DateTimeOffset? DecisionAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }

    // Navigation properties
    private readonly ICollection<SafetyPrerequisite> _safetyPrerequisites = new List<SafetyPrerequisite>();
    public IReadOnlyCollection<SafetyPrerequisite> SafetyPrerequisites => (IReadOnlyCollection<SafetyPrerequisite>)_safetyPrerequisites;

    private readonly ICollection<ApprovalAction> _approvalActions = new List<ApprovalAction>();
    public IReadOnlyCollection<ApprovalAction> ApprovalActions => (IReadOnlyCollection<ApprovalAction>)_approvalActions;

    // Computed property
    public bool HasUnmetMandatorySafetyPrerequisites =>
        _safetyPrerequisites.Any(sp => sp.IsMandatory && !sp.CompletedAtUtc.HasValue);

    // EF Core parameterless constructor
    private WorkOrder()
    {
        // Let EF Core materialize the properties. 
        // Initializing to Guid.Empty or MinValue here can interfere with EF Core's change tracking.
        Title = string.Empty;
        Symptom = string.Empty;
        EquipmentName = string.Empty;
        CreatedBy = string.Empty;
    }

    public WorkOrder(
        string title,
        string symptom,
        string equipmentName,
        string createdBy,
        string? equipmentAssetNumber = null,
        string? manualRevision = null,
        string? location = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        if (string.IsNullOrWhiteSpace(symptom))
            throw new ArgumentException("Symptom cannot be empty.", nameof(symptom));
        if (string.IsNullOrWhiteSpace(equipmentName))
            throw new ArgumentException("EquipmentName cannot be empty.", nameof(equipmentName));
        if (string.IsNullOrWhiteSpace(createdBy))
            throw new ArgumentException("CreatedBy cannot be empty.", nameof(createdBy));

        Id = Guid.NewGuid();
        Title = title;
        Symptom = symptom;
        EquipmentName = equipmentName;
        EquipmentAssetNumber = equipmentAssetNumber;
        ManualRevision = manualRevision;
        Location = location;
        CreatedBy = createdBy;
        Status = WorkOrderStatus.Draft;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private void UpdateTimestamp()
    {
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public bool CanModifySafetyPrerequisites()
    {
        return Status == WorkOrderStatus.Draft || Status == WorkOrderStatus.Rejected;
    }

    private bool CanCompleteSafetyPrerequisites()
    {
        return Status != WorkOrderStatus.Dispatched && Status != WorkOrderStatus.Cancelled;
    }

    public SafetyPrerequisite AddSafetyPrerequisite(string description, bool isMandatory = true, int sortOrder = 0)
    {
        if (!CanModifySafetyPrerequisites())
            throw new InvalidOperationException($"Cannot add safety prerequisites when work order status is {Status}.");

        var prerequisite = new SafetyPrerequisite(Id, description, isMandatory, sortOrder);
        _safetyPrerequisites.Add(prerequisite);
        
        // Note: We intentionally do NOT call UpdateTimestamp() here. 
        // Modifying the parent's timestamp when only a child entity is added causes 
        // DbUpdateConcurrencyException in EF Core + PostgreSQL due to timestamp precision truncation.
        return prerequisite;
    }

    public void CompleteSafetyPrerequisite(Guid prerequisiteId, string completedBy, string? completionNote = null)
    {
        if (!CanCompleteSafetyPrerequisites())
            throw new InvalidOperationException($"Cannot complete safety prerequisites when work order status is {Status}.");

        var prerequisite = _safetyPrerequisites.FirstOrDefault(sp => sp.Id == prerequisiteId)
            ?? throw new ArgumentException($"Safety prerequisite with id {prerequisiteId} not found.", nameof(prerequisiteId));

        prerequisite.MarkCompleted(completedBy, completionNote);
        // Note: Same as above, avoiding parent timestamp update to prevent concurrency exceptions.
    }

    public void SubmitForApproval(string submittedBy)
    {
        if (!CanModifySafetyPrerequisites())
            throw new InvalidOperationException($"Cannot submit work order when status is {Status}.");

        if (!_safetyPrerequisites.Any())
            throw new InvalidOperationException("Work order must have at least one safety prerequisite before submission.");

        if (HasUnmetMandatorySafetyPrerequisites)
            throw new InvalidOperationException("All mandatory safety prerequisites must be completed before submission.");

        Status = WorkOrderStatus.PendingApproval;
        _approvalActions.Add(new ApprovalAction(Id, ApprovalActionType.Submitted, submittedBy));
        UpdateTimestamp();
    }

    public void Approve(string approverUserId, string? comment = null)
    {
        if (Status != WorkOrderStatus.PendingApproval)
            throw new InvalidOperationException($"Only PendingApproval work orders can be approved. Current status: {Status}");

        if (HasUnmetMandatorySafetyPrerequisites)
            throw new InvalidOperationException("All mandatory safety prerequisites must be completed before approval.");

        Status = WorkOrderStatus.Approved;
        DecisionBy = approverUserId;
        DecisionAtUtc = DateTimeOffset.UtcNow;
        DecisionComment = comment;
        _approvalActions.Add(new ApprovalAction(Id, ApprovalActionType.Approved, approverUserId, comment));
        UpdateTimestamp();
    }

    public void EditAndApprove(
        string approverUserId, 
        string? comment,
        string? title,
        string? symptom,
        string? equipmentName,
        string? equipmentAssetNumber,
        string? manualRevision,
        string? location)
    {
        if (Status != WorkOrderStatus.PendingApproval)
            throw new InvalidOperationException($"Only PendingApproval work orders can be edited and approved. Current status: {Status}");

        if (HasUnmetMandatorySafetyPrerequisites)
            throw new InvalidOperationException("All mandatory safety prerequisites must be completed before approval.");

        var changes = new List<string>();
        if (!string.IsNullOrWhiteSpace(title) && title != Title) { Title = title; changes.Add("Title"); }
        if (!string.IsNullOrWhiteSpace(symptom) && symptom != Symptom) { Symptom = symptom; changes.Add("Symptom"); }
        if (!string.IsNullOrWhiteSpace(equipmentName) && equipmentName != EquipmentName) { EquipmentName = equipmentName; changes.Add("EquipmentName"); }
        if (equipmentAssetNumber != EquipmentAssetNumber) { EquipmentAssetNumber = equipmentAssetNumber; changes.Add("EquipmentAssetNumber"); }
        if (manualRevision != ManualRevision) { ManualRevision = manualRevision; changes.Add("ManualRevision"); }
        if (location != Location) { Location = location; changes.Add("Location"); }

        Status = WorkOrderStatus.Approved;
        DecisionBy = approverUserId;
        DecisionAtUtc = DateTimeOffset.UtcNow;
        DecisionComment = comment;
        
        var editsSummary = changes.Count > 0 ? $"Edited: {string.Join(", ", changes)}" : "No fields edited.";
        var auditComment = string.IsNullOrWhiteSpace(comment) ? editsSummary : $"{comment} | {editsSummary}";

        _approvalActions.Add(new ApprovalAction(Id, Enums.ApprovalActionType.EditedAndApproved, approverUserId, auditComment));
        UpdateTimestamp();
    }

    public void Reject(string approverUserId, string? comment = null)
    {
        if (Status != WorkOrderStatus.PendingApproval)
            throw new InvalidOperationException($"Only PendingApproval work orders can be rejected. Current status: {Status}");

        Status = WorkOrderStatus.Rejected;
        DecisionBy = approverUserId;
        DecisionAtUtc = DateTimeOffset.UtcNow;
        DecisionComment = comment;
        _approvalActions.Add(new ApprovalAction(Id, ApprovalActionType.Rejected, approverUserId, comment));
        UpdateTimestamp();
    }

    public void MarkDispatched()
    {
        if (Status != WorkOrderStatus.Approved)
            throw new InvalidOperationException($"Only Approved work orders can be dispatched. Current status: {Status}");

        Status = WorkOrderStatus.Dispatched;
        _approvalActions.Add(new ApprovalAction(Id, ApprovalActionType.Dispatched, DecisionBy ?? CreatedBy));
        UpdateTimestamp();
    }

    /// <summary>
    /// Cancels an order that is still in play: PendingApproval (submitted, nobody decided yet) or
    /// Approved (decided, not yet dispatched). The other statuses are deliberately closed:
    /// Draft belongs to the person who raised it, Rejected can be edited and resubmitted, Dispatched
    /// is work in progress that needs a close-out rather than a cancellation, and Cancelled is final.
    /// </summary>
    /// <remarks>
    /// The cancellation is a decision, so it is recorded like one: it becomes the latest decision on
    /// the order and it adds a Cancelled action to the audit trail. Earlier decisions survive in that
    /// trail, which is why the fleet view can still find an order by the supervisor who approved it
    /// before it was cancelled.
    /// </remarks>
    public void Cancel(string cancelledByUserId, string? comment = null)
    {
        if (Status != WorkOrderStatus.PendingApproval && Status != WorkOrderStatus.Approved)
            throw new InvalidOperationException($"Only PendingApproval or Approved work orders can be cancelled. Current status: {Status}");

        // Built before anything changes, so an empty actor is rejected while the order is still intact.
        var cancellation = new ApprovalAction(Id, ApprovalActionType.Cancelled, cancelledByUserId, comment);

        Status = WorkOrderStatus.Cancelled;
        DecisionBy = cancelledByUserId;
        DecisionAtUtc = DateTimeOffset.UtcNow;
        DecisionComment = comment;
        _approvalActions.Add(cancellation);
        UpdateTimestamp();
    }
}