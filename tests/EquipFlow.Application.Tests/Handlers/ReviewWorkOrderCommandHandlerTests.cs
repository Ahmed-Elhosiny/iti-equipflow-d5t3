using EquipFlow.Application.Common;
using EquipFlow.Application.Tests.Fakes;
using EquipFlow.Application.WorkOrders;
using EquipFlow.Application.WorkOrders.Commands;
using EquipFlow.Application.WorkOrders.Handlers;
using EquipFlow.Domain.Constants;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Tests.Handlers;

public class ReviewWorkOrderCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_ThrowsWorkOrderNotFoundException_WhenWorkOrderDoesNotExist()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var handler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        var command = new ReviewWorkOrderCommand(
            Guid.NewGuid(),
            WorkOrderReviewDecision.Approve,
            "Test User",
            null,
            ReviewerRole: Roles.Engineer);

        // Act & Assert
        await Assert.ThrowsAsync<WorkOrderNotFoundException>(() => handler.Handle(command));
    }

    [Fact]
    public async Task HandleAsync_ApprovesPendingApprovalWorkOrder()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order and submit it for approval
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(
            workOrderId,
            "Wear safety goggles",
            true,
            1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            "Test User",
            null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(
            workOrderId,
            "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            "Approver User",
            "Looks good",
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        Assert.Equal(WorkOrderStatus.Approved, savedWorkOrder.Status);
        Assert.Equal("Approver User", savedWorkOrder.DecisionBy);
        Assert.Equal("Looks good", savedWorkOrder.DecisionComment);
    }

    [Fact]
    public async Task HandleAsync_RecordsApprovalActionTypeApproved()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order and submit it for approval
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(
            workOrderId,
            "Wear safety goggles",
            true,
            1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            "Test User",
            null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(
            workOrderId,
            "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            "Approver User",
            null,
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        var approvedAction = Assert.Single(savedWorkOrder.ApprovalActions.Where(a => a.ActionType == ApprovalActionType.Approved));
        Assert.Equal("Approver User", approvedAction.ActorUserId);
    }

    [Fact]
    public async Task HandleAsync_RejectsPendingApprovalWorkOrder()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order and submit it for approval
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(
            workOrderId,
            "Wear safety goggles",
            true,
            1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            "Test User",
            null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(
            workOrderId,
            "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Reject,
            "Reviewer User",
            "Needs more work",
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        Assert.Equal(WorkOrderStatus.Rejected, savedWorkOrder.Status);
        Assert.Equal("Reviewer User", savedWorkOrder.DecisionBy);
        Assert.Equal("Needs more work", savedWorkOrder.DecisionComment);
    }

    [Fact]
    public async Task HandleAsync_RecordsApprovalActionTypeRejected()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order and submit it for approval
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(
            workOrderId,
            "Wear safety goggles",
            true,
            1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            "Test User",
            null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(
            workOrderId,
            "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Reject,
            "Reviewer User",
            null,
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        var rejectedAction = Assert.Single(savedWorkOrder.ApprovalActions.Where(a => a.ActionType == ApprovalActionType.Rejected));
        Assert.Equal("Reviewer User", rejectedAction.ActorUserId);
    }

    [Fact]
    public async Task HandleAsync_PropagatesDomainError_WhenWorkOrderNotPendingApproval()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order but don't submit it (it stays in Draft)
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            "Approver User",
            null,
            ReviewerRole: Roles.Engineer);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => reviewHandler.Handle(command));
    }

    [Fact]
    public async Task HandleAsync_CallsSaveChangesAsync()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        // First create a work order and submit it for approval
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(
            workOrderId,
            "Wear safety goggles",
            true,
            1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            "Test User",
            null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(
            workOrderId,
            "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            "Approver User",
            null,
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task HandleAsync_ThrowsArgumentException_WhenReviewerUserIdIsEmpty()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var handler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        var command = new ReviewWorkOrderCommand(
            Guid.NewGuid(),
            WorkOrderReviewDecision.Approve,
            "",
            null,
            ReviewerRole: Roles.Engineer);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(command));
    }

        [Fact]
    public async Task HandleAsync_EditsAndApprovesPendingApprovalWorkOrder()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand("Test Title", "Test Symptom", "Test Equipment", "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(workOrderId, "Wear safety goggles", true, 1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(workOrderId, prerequisiteId, "Test User", null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(workOrderId, "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.EditAndApprove,
            "Approver User",
            "Adjusted details",
            null, // CorrelationId
            "New Title",
            "New Symptom",
            null, null, null, null,
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        Assert.Equal(WorkOrderStatus.Approved, savedWorkOrder.Status);
        Assert.Equal("New Title", savedWorkOrder.Title);
        Assert.Equal("New Symptom", savedWorkOrder.Symptom);
        Assert.Equal("Approver User", savedWorkOrder.DecisionBy);
    }

    [Fact]
    public async Task HandleAsync_RecordsApprovalActionTypeEditedAndApproved()
    {
        // Arrange
        var repository = new FakeWorkOrderRepository();
        var reviewHandler = new ReviewWorkOrderCommandHandler(repository, new FakeUserRepository());
        
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var createCommand = new CreateWorkOrderCommand("Test Title", "Test Symptom", "Test Equipment", "Test User");
        var workOrderId = await createHandler.Handle(createCommand);

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        var addCommand = new AddSafetyPrerequisiteCommand(workOrderId, "Wear safety goggles", true, 1);
        await addHandler.Handle(addCommand);

        var workOrder = repository.GetSavedWorkOrder(workOrderId);
        var prerequisiteId = workOrder!.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        var completeCommand = new CompleteSafetyPrerequisiteCommand(workOrderId, prerequisiteId, "Test User", null);
        await completeHandler.Handle(completeCommand);

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        var submitCommand = new SubmitWorkOrderForApprovalCommand(workOrderId, "Test User");
        await submitHandler.Handle(submitCommand);

        var command = new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.EditAndApprove,
            "Approver User",
            null,
            null,
            "New Title",
            null, null, null, null, null,
            ReviewerRole: Roles.Engineer);

        // Act
        await reviewHandler.Handle(command);

        // Assert
        var savedWorkOrder = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(savedWorkOrder);
        var editedAction = Assert.Single(savedWorkOrder.ApprovalActions.Where(a => a.ActionType == ApprovalActionType.EditedAndApproved));
        Assert.Equal("Approver User", editedAction.ActorUserId);
        Assert.Contains("Edited: Title", editedAction.Comment);
    }

    /// <summary>
    /// A submitted order raised by <paramref name="raiserId"/>, ready for a decision.
    /// </summary>
    private static async Task<Guid> SubmittedOrderAsync(
        FakeWorkOrderRepository repository,
        Guid raiserId,
        string raiserName)
    {
        var createHandler = new CreateWorkOrderCommandHandler(repository);
        var workOrderId = await createHandler.Handle(new CreateWorkOrderCommand(
            "Test Title",
            "Test Symptom",
            "Test Equipment",
            raiserId.ToString()));

        var addHandler = new AddSafetyPrerequisiteCommandHandler(repository);
        await addHandler.Handle(new AddSafetyPrerequisiteCommand(workOrderId, "Wear safety goggles", true, 1));

        var workOrder = repository.GetSavedWorkOrder(workOrderId)!;
        var prerequisiteId = workOrder.SafetyPrerequisites.First().Id;

        var completeHandler = new CompleteSafetyPrerequisiteCommandHandler(repository);
        await completeHandler.Handle(new CompleteSafetyPrerequisiteCommand(
            workOrderId,
            prerequisiteId,
            raiserName,
            null));

        var submitHandler = new SubmitWorkOrderForApprovalCommandHandler(repository);
        await submitHandler.Handle(new SubmitWorkOrderForApprovalCommand(workOrderId, raiserName));
        return workOrderId;
    }

    [Fact]
    public async Task HandleAsync_EngineerDecidesATechniciansOrder()
    {
        var repository = new FakeWorkOrderRepository();
        var users = new FakeUserRepository();
        var technician = Guid.NewGuid();
        users.Seed(new User(technician, "tech", "hash", Roles.Technician));

        var workOrderId = await SubmittedOrderAsync(repository, technician, "tech");
        var handler = new ReviewWorkOrderCommandHandler(repository, users);

        await handler.Handle(new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            Guid.NewGuid().ToString(),
            null,
            ReviewerRole: Roles.Engineer));

        Assert.Equal(WorkOrderStatus.Approved, repository.GetSavedWorkOrder(workOrderId)!.Status);
    }

    [Fact]
    public async Task HandleAsync_SupervisorDecidesAnEngineersOrder()
    {
        var repository = new FakeWorkOrderRepository();
        var users = new FakeUserRepository();
        var engineer = Guid.NewGuid();
        users.Seed(new User(engineer, "eng", "hash", Roles.Engineer));

        var workOrderId = await SubmittedOrderAsync(repository, engineer, "eng");
        var handler = new ReviewWorkOrderCommandHandler(repository, users);

        await handler.Handle(new ReviewWorkOrderCommand(
            workOrderId,
            WorkOrderReviewDecision.Approve,
            Guid.NewGuid().ToString(),
            null,
            ReviewerRole: Roles.Supervisor));

        Assert.Equal(WorkOrderStatus.Approved, repository.GetSavedWorkOrder(workOrderId)!.Status);
    }

    [Fact]
    public async Task HandleAsync_SupervisorIsRefusedATechniciansOrder()
    {
        var repository = new FakeWorkOrderRepository();
        var users = new FakeUserRepository();
        var technician = Guid.NewGuid();
        users.Seed(new User(technician, "tech", "hash", Roles.Technician));

        var workOrderId = await SubmittedOrderAsync(repository, technician, "tech");
        var handler = new ReviewWorkOrderCommandHandler(repository, users);

        await Assert.ThrowsAsync<WorkOrderApprovalNotYoursException>(() => handler.Handle(
            new ReviewWorkOrderCommand(
                workOrderId,
                WorkOrderReviewDecision.Approve,
                Guid.NewGuid().ToString(),
                null,
                ReviewerRole: Roles.Supervisor)));

        Assert.Equal(WorkOrderStatus.PendingApproval, repository.GetSavedWorkOrder(workOrderId)!.Status);
    }

    [Fact]
    public async Task HandleAsync_EngineerIsRefusedHisOwnOrder()
    {
        var repository = new FakeWorkOrderRepository();
        var users = new FakeUserRepository();
        var engineer = Guid.NewGuid();
        users.Seed(new User(engineer, "eng", "hash", Roles.Engineer));

        var workOrderId = await SubmittedOrderAsync(repository, engineer, "eng");
        var handler = new ReviewWorkOrderCommandHandler(repository, users);

        await Assert.ThrowsAsync<WorkOrderApprovalNotYoursException>(() => handler.Handle(
            new ReviewWorkOrderCommand(
                workOrderId,
                WorkOrderReviewDecision.Approve,
                engineer.ToString(),
                null,
                ReviewerRole: Roles.Engineer)));

        Assert.Equal(WorkOrderStatus.PendingApproval, repository.GetSavedWorkOrder(workOrderId)!.Status);
    }
}
