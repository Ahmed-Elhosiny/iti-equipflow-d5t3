using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EquipFlow.Application.Common;
using EquipFlow.Application.WorkOrders.Ports;
using EquipFlow.Application.WorkOrders.Queries;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// The fleet-wide list (FR-036) and the cancellation exit, exercised through the HTTP pipeline so the
/// role policy, the query binding and the repository filtering are all covered together.
/// </summary>
public sealed class WorkOrderFleetEndpointsTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly JsonSerializerOptions TestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly Guid TechnicianId = Guid.Parse("00000000-0000-0000-0000-000000000011");
    private static readonly Guid OtherTechnicianId = Guid.Parse("00000000-0000-0000-0000-000000000012");
    private static readonly Guid SupervisorId = Guid.Parse("00000000-0000-0000-0000-000000000013");
    private static readonly Guid OtherSupervisorId = Guid.Parse("00000000-0000-0000-0000-000000000014");

    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public WorkOrderFleetEndpointsTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    // --- Access -------------------------------------------------------------------------------

    [Theory]
    [InlineData("Technician")]
    [InlineData("Manager")]
    public async Task Fleet_Returns403_ForRolesWithoutFleetVisibility(string role)
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/fleet", role, TechnicianId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Fleet_Returns401_WithoutAnAuthenticatedUser()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/workorders/fleet");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Supervisor")]
    [InlineData("Engineer")]
    public async Task Fleet_ReturnsOrdersFromEveryUser_ForTheFleetRoles(string role)
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Raised by a technician"));
        await SeedAsync(NewSubmittedWorkOrder(OtherTechnicianId, equipment, "Raised by another technician"));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}",
            role,
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(2);
        body.Items.Select(item => item.CreatedBy).Should().BeEquivalentTo(
            new[] { TechnicianId.ToString(), OtherTechnicianId.ToString() });
    }

    // --- Filters ------------------------------------------------------------------------------

    [Fact]
    public async Task Fleet_FiltersByStatus()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewWorkOrder(TechnicianId, equipment, "Still a draft"));
        await SeedAsync(CreateApprovedWorkOrder(TechnicianId, equipment, "Approved and waiting"));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&status=Approved",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Should().OnlyContain(item => item.Status == WorkOrderStatus.Approved);
        body.Items.Single().Title.Should().Be("Approved and waiting");
    }

    [Fact]
    public async Task Fleet_FiltersByCreatedBy()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Mine"));
        await SeedAsync(NewSubmittedWorkOrder(OtherTechnicianId, equipment, "Theirs"));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&createdBy={OtherTechnicianId}",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Single().Title.Should().Be("Theirs");
    }

    [Fact]
    public async Task Fleet_ResolvesCreatedByMe_ToTheCaller()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(SupervisorId, equipment, "Raised by the caller"));
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Raised by someone else"));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&createdBy=me",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Single().Title.Should().Be("Raised by the caller");
    }

    [Fact]
    public async Task Fleet_FiltersByEquipmentFragmentIgnoringCase()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "On the pump"));
        await SeedAsync(NewWorkOrder(TechnicianId, UniqueEquipment(), "On something else"));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment.ToUpperInvariant()}",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Single().Title.Should().Be("On the pump");
    }

    [Fact]
    public async Task Fleet_FiltersByCreatedDate_AndADateOnlyEndCoversTheWholeDay()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(
            NewSubmittedWorkOrder(TechnicianId, equipment, "January order"),
            new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero));
        await SeedAsync(
            NewSubmittedWorkOrder(TechnicianId, equipment, "February order"),
            new DateTimeOffset(2026, 2, 10, 12, 0, 0, TimeSpan.Zero));

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&createdFrom=2026-02-01&createdTo=2026-02-10",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Single().Title.Should().Be("February order");
    }

    [Fact]
    public async Task Fleet_ReturnsTheOrdersTheCallerDecided_IncludingOneCancelledBySomeoneElse()
    {
        var equipment = UniqueEquipment();

        // Approved by the caller, then cancelled by another supervisor: the decision fields now name
        // the canceller, but the caller's approval is still in the audit trail.
        var decidedThenCancelled = CreateApprovedWorkOrder(TechnicianId, equipment, "Approved then cancelled");
        decidedThenCancelled.Cancel(OtherSupervisorId.ToString(), "Repaired under warranty");
        await SeedAsync(decidedThenCancelled);

        var decidedBySomeoneElse = CreateApprovedWorkOrder(TechnicianId, equipment, "Approved by the other supervisor", OtherSupervisorId);
        await SeedAsync(decidedBySomeoneElse);

        var neverDecided = NewWorkOrder(TechnicianId, equipment, "Still waiting");
        await SeedAsync(neverDecided);

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&decidedBy=me",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.TotalCount.Should().Be(1);
        body.Items.Single().Id.Should().Be(decidedThenCancelled.Id);
        body.Items.Single().Status.Should().Be(WorkOrderStatus.Cancelled);
    }

    // --- Paging -------------------------------------------------------------------------------

    [Fact]
    public async Task Fleet_PagesTheResults_NewestFirst()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Oldest"), new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero));
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Middle"), new DateTimeOffset(2026, 3, 2, 8, 0, 0, TimeSpan.Zero));
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Newest"), new DateTimeOffset(2026, 3, 3, 8, 0, 0, TimeSpan.Zero));

        using var firstRequest = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&page=1&pageSize=2",
            "Supervisor",
            SupervisorId);
        using var firstResponse = await client.SendAsync(firstRequest);
        var firstPage = await ReadPageAsync(firstResponse);

        firstPage.TotalCount.Should().Be(3);
        firstPage.TotalPages.Should().Be(2);
        firstPage.Page.Should().Be(1);
        firstPage.PageSize.Should().Be(2);
        firstPage.Items.Select(item => item.Title).Should().Equal("Newest", "Middle");

        using var secondRequest = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?equipment={equipment}&page=2&pageSize=2",
            "Supervisor",
            SupervisorId);
        using var secondResponse = await client.SendAsync(secondRequest);
        var secondPage = await ReadPageAsync(secondResponse);

        secondPage.TotalCount.Should().Be(3);
        secondPage.Items.Select(item => item.Title).Should().Equal("Oldest");
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task Fleet_Returns400_ForPagingOutsideTheAllowedRange(string query)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?{query}",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("createdBy=the+technician")]
    [InlineData("decidedBy=somebody")]
    public async Task Fleet_Returns400_ForAUserFilterThatIsNeitherAUserIdNorMe(string query)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/fleet?{query}",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fleet_Returns400_ForADateThatIsNotADate()
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/workorders/fleet?createdFrom=last+week",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fleet_Returns400_WhenTheDateWindowEndsBeforeItStarts()
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/workorders/fleet?createdFrom=2026-02-10&createdTo=2026-02-01",
            "Supervisor",
            SupervisorId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- Cancellation -------------------------------------------------------------------------

    [Theory]
    [InlineData("Technician")]
    [InlineData("Engineer")]
    [InlineData("Manager")]
    public async Task Cancel_Returns403_ForRolesThatDoNotOwnTheDecision(string role)
    {
        var workOrder = await SeedAsync(CreateSubmittedWorkOrder(TechnicianId, UniqueEquipment()));

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/cancel",
            role,
            TechnicianId);
        request.Content = JsonContent.Create(new { comment = "No longer needed" });
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cancel_Returns404_ForAWorkOrderThatDoesNotExist()
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{Guid.NewGuid()}/cancel",
            "Supervisor",
            SupervisorId);
        request.Content = JsonContent.Create(new { comment = "No longer needed" });
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cancel_Returns409_ForADraft()
    {
        var workOrder = await SeedAsync(NewWorkOrder(TechnicianId, UniqueEquipment(), "Still a draft"));

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/cancel",
            "Supervisor",
            SupervisorId);
        request.Content = JsonContent.Create(new { comment = "No longer needed" });
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancel_Returns409_ForADispatchedWorkOrder()
    {
        var dispatched = CreateApprovedWorkOrder(TechnicianId, UniqueEquipment(), "Already dispatched");
        dispatched.MarkDispatched();
        var workOrder = await SeedAsync(dispatched);

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/cancel",
            "Supervisor",
            SupervisorId);
        request.Content = JsonContent.Create(new { comment = "Stop work" });
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancel_Returns204_AndRecordsTheCancellation()
    {
        var workOrder = CreateSubmittedWorkOrder(TechnicianId, UniqueEquipment());
        var repository = new StubWorkOrderRepository(workOrder);

        using var customFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IWorkOrderRepository>();
                services.AddSingleton<IWorkOrderRepository>(repository);
            }));
        using var customClient = customFactory.CreateClient();

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/cancel",
            "Supervisor",
            SupervisorId);
        request.Content = JsonContent.Create(new { comment = "Duplicate of WO-118" });
        using var response = await customClient.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        repository.SaveCalled.Should().BeTrue();
        repository.SavedWorkOrder.Status.Should().Be(WorkOrderStatus.Cancelled);
        repository.SavedWorkOrder.DecisionBy.Should().Be(SupervisorId.ToString());
        repository.SavedWorkOrder.ApprovalActions.Should().Contain(action =>
            action.ActionType == ApprovalActionType.Cancelled &&
            action.ActorUserId == SupervisorId.ToString() &&
            action.Comment == "Duplicate of WO-118");
    }

    // --- Helpers ------------------------------------------------------------------------------

    private static string UniqueEquipment() => $"Pump-{Guid.NewGuid():N}";

    [Theory]
    [InlineData("Supervisor")]
    [InlineData("Engineer")]
    public async Task Fleet_HidesAnotherPersonsDraft_WhateverTheRole(string role)
    {
        var equipment = UniqueEquipment();
        var draftTitle = "unfinished " + equipment;
        var visibleTitle = "submitted " + equipment;
        await SeedAsync(NewWorkOrder(OtherTechnicianId, equipment, draftTitle));
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, visibleTitle));

        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/fleet", role, TechnicianId);
        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await ReadPageAsync(response);
        body.Items.Should().Contain(item => item.Title == visibleTitle);
        body.Items.Should().NotContain(item => item.Title == draftTitle);
    }

    [Fact]
    public async Task Fleet_ShowsTheCallersOwnDraft()
    {
        var equipment = UniqueEquipment();
        var title = "my own draft " + equipment;
        await SeedAsync(NewWorkOrder(TechnicianId, equipment, title));

        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/fleet", "Engineer", TechnicianId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        body.Items.Should().Contain(item => item.Title == title);
    }

    private static WorkOrder NewWorkOrder(Guid createdBy, string equipment, string title) =>
        new(title, "Symptom reported by the operator", equipment, createdBy.ToString());

    /// <summary>
    /// A submitted order: what a fleet view is for. A draft stays with its author, so the tests that
    /// need one user's order to be visible to another submit it first.
    /// </summary>
    private static WorkOrder NewSubmittedWorkOrder(Guid createdBy, string equipment, string title)
    {
        var workOrder = NewWorkOrder(createdBy, equipment, title);
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out and tag out", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, createdBy.ToString());
        workOrder.SubmitForApproval(createdBy.ToString());
        return workOrder;
    }

    private static WorkOrder CreateSubmittedWorkOrder(Guid createdBy, string equipment)
    {
        var workOrder = NewWorkOrder(createdBy, equipment, "Submitted and waiting");
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out and tag out", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, createdBy.ToString());
        workOrder.SubmitForApproval(createdBy.ToString());
        return workOrder;
    }

    private static WorkOrder CreateApprovedWorkOrder(
        Guid createdBy,
        string equipment,
        string title,
        Guid? approver = null)
    {
        var workOrder = NewWorkOrder(createdBy, equipment, title);
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out and tag out", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, createdBy.ToString());
        workOrder.SubmitForApproval(createdBy.ToString());
        workOrder.Approve((approver ?? SupervisorId).ToString(), "Scope looks right");
        return workOrder;
    }

    [Fact]
    public async Task Fleet_NamesThePersonWhoRaisedTheOrder()
    {
        var equipment = UniqueEquipment();
        var username = "raiser-" + Guid.NewGuid().ToString("N")[..8];
        await SeedAccountAsync(TechnicianId, username);
        await SeedAsync(NewSubmittedWorkOrder(TechnicianId, equipment, "Raised by a named person"));

        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/fleet", "Supervisor", TechnicianId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        var row = body.Items.Single(item => item.EquipmentName == equipment);
        row.CreatedByUsername.Should().Be(username);
    }

    [Fact]
    public async Task Fleet_LeavesTheNameNullWhenTheCreatorNoLongerExists()
    {
        var equipment = UniqueEquipment();
        await SeedAsync(NewSubmittedWorkOrder(Guid.NewGuid(), equipment, "Raised by a deleted login"));

        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/fleet", "Supervisor", TechnicianId);
        using var response = await client.SendAsync(request);

        var body = await ReadPageAsync(response);
        var row = body.Items.Single(item => item.EquipmentName == equipment);

        // Null, not a made-up person: the screen has to say it does not know, not invent a colleague.
        row.CreatedByUsername.Should().BeNull();
    }

    private async Task SeedAccountAsync(Guid id, string username)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        if (dbContext.Users.Any(account => account.Id == id))
        {
            return;
        }

        dbContext.Users.Add(new User(id, username, "hash", "Technician"));
        await dbContext.SaveChangesAsync();
    }

    private async Task<WorkOrder> SeedAsync(WorkOrder workOrder, DateTimeOffset? createdAtUtc = null)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.WorkOrders.Add(workOrder);

        if (createdAtUtc.HasValue)
        {
            dbContext.Entry(workOrder)
                .Property(nameof(WorkOrder.CreatedAtUtc))
                .CurrentValue = createdAtUtc.Value;
        }

        await dbContext.SaveChangesAsync();
        return workOrder;
    }

    private static async Task<PagedResult<WorkOrderDto>> ReadPageAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<PagedResult<WorkOrderDto>>(TestJsonOptions);
        body.Should().NotBeNull();
        return body!;
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string role,
        Guid userId)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        return request;
    }

    /// <summary>
    /// A repository stand-in for the cancellation success path. The in-memory provider the HTTP tests
    /// run on cannot execute the repository's <c>ExecuteUpdate</c> write, so the transition is checked
    /// against this instead: the request still travels the real pipeline, role policy and handler.
    /// </summary>
    private sealed class StubWorkOrderRepository(WorkOrder workOrder) : IWorkOrderRepository
    {
        public WorkOrder SavedWorkOrder { get; private set; } = workOrder;

        public bool SaveCalled { get; private set; }

        public Task<WorkOrder?> GetByIdAsync(Guid workOrderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedWorkOrder.Id == workOrderId ? SavedWorkOrder : null);

        public Task<WorkOrder?> GetByIdNoTrackingAsync(Guid workOrderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedWorkOrder.Id == workOrderId ? SavedWorkOrder : null);

        public Task SaveStateTransitionAsync(WorkOrder workOrderToSave, CancellationToken cancellationToken = default)
        {
            SavedWorkOrder = workOrderToSave;
            SaveCalled = true;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<WorkOrder>> GetByUserIdAsync(Guid userId, WorkOrderStatus? statusFilter = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<WorkOrder>> GetByStatusAsync(WorkOrderStatus status, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<WorkOrder> Items, int TotalCount)> SearchAsync(WorkOrderSearchCriteria criteria, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddAsync(WorkOrder workOrderToAdd, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddSafetyPrerequisiteAsync(SafetyPrerequisite prerequisite, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<WorkOrder>> GetByEquipmentNameAsync(string equipmentName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
