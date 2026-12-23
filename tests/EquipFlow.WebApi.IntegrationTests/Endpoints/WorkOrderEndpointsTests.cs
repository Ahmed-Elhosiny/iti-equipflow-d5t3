using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EquipFlow.Application.WorkOrders.Queries;
using EquipFlow.Domain.Entities;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class WorkOrderEndpointsTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly Guid CurrentUserId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly HttpClient client;
      private static readonly JsonSerializerOptions TestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly EquipFlowWebApplicationFactory factory;

    public WorkOrderEndpointsTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetWorkOrderById_ReturnsWorkOrder_WhenExists()
    {
        var workOrder = await AddWorkOrderAsync(CurrentUserId.ToString(), "GET by ID");

        using var request = CreateRequest(
            HttpMethod.Get,
            $"/api/workorders/{workOrder.Id}",
            "Technician");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WorkOrderDto>(TestJsonOptions);
        body.Should().NotBeNull();
        body!.Id.Should().Be(workOrder.Id);
        body.Title.Should().Be("GET by ID");
        body.Status.Should().Be(Domain.Enums.WorkOrderStatus.Draft);
        body.CreatedBy.Should().Be(CurrentUserId.ToString());
    }

    [Fact]
    public async Task GetWorkOrdersByUser_ReturnsOnlyUserOrders()
    {
        var otherUserId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        await AddWorkOrderAsync(CurrentUserId.ToString(), "Current user's order");
        await AddWorkOrderAsync(otherUserId.ToString(), "Other user's order");

        using var request = CreateRequest(HttpMethod.Get, "/api/workorders", "Technician");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<WorkOrderDto>>(TestJsonOptions);
        body.Should().NotBeNull();
        body!.Should().OnlyContain(workOrder => workOrder.CreatedBy == CurrentUserId.ToString());
        body.Should().Contain(workOrder => workOrder.Title == "Current user's order");
        body.Should().NotContain(workOrder => workOrder.Title == "Other user's order");
    }

    [Fact]
    public async Task GetPendingApprovals_AsEngineer_ReturnsTheQueue()
    {
        // Approval is the engineer's decision now, so the queue is his.
        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/workorders/pending-approvals",
            "Engineer");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("Technician")]
    [InlineData("Manager")]
    public async Task GetPendingApprovals_WhenTheCallerDoesNotApprove_Returns403(string role)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            "/api/workorders/pending-approvals",
            role);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("edit-and-approve")]
    public async Task DecideWorkOrder_AsEngineer_ReachesTheHandler(string action)
    {
        // A work order that does not exist, so the answer is 404 rather than 403: the engineer is
        // past the role gate and into the handler.
        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{Guid.NewGuid()}/{action}",
            "Engineer");
        request.Content = JsonContent.Create(new { comment = "Looks right" });

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("approve", "Technician")]
    [InlineData("approve", "Manager")]
    [InlineData("reject", "Technician")]
    [InlineData("reject", "Manager")]
    [InlineData("edit-and-approve", "Technician")]
    [InlineData("edit-and-approve", "Manager")]
    public async Task DecideWorkOrder_WhenTheCallerDoesNotApprove_Returns403(string action, string role)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{Guid.NewGuid()}/{action}",
            role);
        request.Content = JsonContent.Create(new { comment = "Looks right" });

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("dispatch", "Engineer")]
    [InlineData("dispatch", "Technician")]
    [InlineData("cancel", "Engineer")]
    public async Task RunTheCrew_WhenTheCallerDoesNotRunIt_Returns403(string action, string role)
    {
        // Dispatching and cancelling stay with the supervisor, who runs the crew and the schedule.
        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{Guid.NewGuid()}/{action}",
            role);
        request.Content = JsonContent.Create(new { comment = "On its way" });

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateWorkOrder_AsManager_Returns403()
    {
        // The manager keeps accounts, allowance and the machine registry, and raises no work orders.
        using var request = CreateRequest(HttpMethod.Post, "/api/workorders", "Manager");
        request.Content = JsonContent.Create(new
        {
            title = "Pump vibrating",
            symptom = "Vibration at the bearing",
            equipmentName = "P-101"
        });

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SubmitWorkOrder_AsManager_Returns403()
    {
        var workOrder = await AddWorkOrderAsync(CurrentUserId.ToString(), "Submitted by a manager");

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/submit",
            "Manager");
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reject_AsTheRoutedRole_GetsPastTheRoleGate()
    {
        // Raised by a Technician, so the order waits on the Engineer. The reject must not be refused
        // as "the other approving role": that refusal was the bug, and it was invisible because the
        // old test posted against an id that does not exist and got its 404 first.
        var technician = await SeedAccountAsync("Technician");
        var engineer = await SeedAccountAsync("Engineer");
        var workOrder = await AddPendingWorkOrderAsync(technician, "Reject me");

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/reject",
            "Engineer",
            engineer);
        request.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());
        request.Content = JsonContent.Create(new { comment = "Wrong parts" });

        using var response = await client.SendAsync(request);

        // This test host cannot run the state transition itself (the repository uses ExecuteUpdate,
        // which the in-memory provider does not support), so the answer here is 409 from the write.
        // What matters is that it is not 403: the caller is the one the order is waiting on, and the
        // handler was reached. The transition itself is asserted in the handler tests.
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        response.StatusCode.Should().NotBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reject_WhenTheCallerIsTheOtherApprovingRole_Returns403()
    {
        // Same order, different side of the matrix: the Supervisor is not the one it waits on.
        var technician = await SeedAccountAsync("Technician");
        var supervisor = await SeedAccountAsync("Supervisor");
        var workOrder = await AddPendingWorkOrderAsync(technician, "Not yours to reject");

        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrder.Id}/reject",
            "Supervisor",
            supervisor);
        request.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());
        request.Content = JsonContent.Create(new { comment = "Wrong parts" });

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> SeedAccountAsync(string role)
    {
        var id = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.Users.Add(new User(id, "crew-" + id.ToString("N")[..8], "hash", role));
        await dbContext.SaveChangesAsync();
        return id;
    }

    private async Task<WorkOrder> AddPendingWorkOrderAsync(Guid createdBy, string title)
    {
        var workOrder = new WorkOrder(title, "Symptom", "Equipment", createdBy.ToString());
        // Submission needs a safety step, and a mandatory one must be done first.
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out the machine");
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, createdBy.ToString());
        workOrder.SubmitForApproval(createdBy.ToString());
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.WorkOrders.Add(workOrder);
        await dbContext.SaveChangesAsync();
        return workOrder;
    }

    private async Task<WorkOrder> AddWorkOrderAsync(string createdBy, string title)
    {
        var workOrder = new WorkOrder(title, "Symptom", "Equipment", createdBy);
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.WorkOrders.Add(workOrder);
        await dbContext.SaveChangesAsync();
        return workOrder;
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string role,
        Guid? userId = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        if (userId is not null)
        {
            request.Headers.Add(TestAuthHandler.UserIdHeader, userId.Value.ToString());
        }
        return request;
    }
}
