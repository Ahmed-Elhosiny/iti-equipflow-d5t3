using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EquipFlow.Application.WorkOrders.Queries;
using EquipFlow.Domain.Constants;
using EquipFlow.Domain.Entities;
using EquipFlow.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

/// <summary>
/// Who decides a work order: an order an Engineer raised waits on a Supervisor, everything else waits
/// on an Engineer, and nobody's own order waits on them. The queue and the actions have to agree, so
/// each case here checks the queue as well as the call.
/// </summary>
public sealed class WorkOrderApprovalRoutingTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private static readonly JsonSerializerOptions TestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public WorkOrderApprovalRoutingTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task EngineersOwnOrder_IsNotInHisQueue_AndHeCannotApproveIt()
    {
        var engineer = await SeedAccountAsync(Roles.Engineer);
        var order = await SeedPendingAsync(engineer, "Raised by the engineer");

        var queue = await GetQueueAsync(engineer, Roles.Engineer);
        queue.Should().NotContain(item => item.Id == order.Id);

        using var response = await DecideAsync(order.Id, "approve", engineer, Roles.Engineer);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task EngineersOwnOrder_WaitsOnTheSupervisor()
    {
        var engineer = await SeedAccountAsync(Roles.Engineer);
        var supervisor = await SeedAccountAsync(Roles.Supervisor);
        var order = await SeedPendingAsync(engineer, "Raised by the engineer");

        // The queue is the routing: this is where the order shows up, and the other queue is empty
        // of it. The decision itself is exercised in the handler tests, because the in-memory
        // provider here cannot run the state transition (ExecuteUpdate is unsupported).
        var queue = await GetQueueAsync(supervisor, Roles.Supervisor);
        queue.Should().Contain(item => item.Id == order.Id);
    }

    [Fact]
    public async Task TechniciansOrder_WaitsOnTheEngineer_AndTheSupervisorIsRefused()
    {
        var technician = await SeedAccountAsync(Roles.Technician);
        var engineer = await SeedAccountAsync(Roles.Engineer);
        var supervisor = await SeedAccountAsync(Roles.Supervisor);
        var order = await SeedPendingAsync(technician, "Raised by the technician");

        var engineerQueue = await GetQueueAsync(engineer, Roles.Engineer);
        engineerQueue.Should().Contain(item => item.Id == order.Id);

        var supervisorQueue = await GetQueueAsync(supervisor, Roles.Supervisor);
        supervisorQueue.Should().NotContain(item => item.Id == order.Id);

        using var refused = await DecideAsync(order.Id, "approve", supervisor, Roles.Supervisor);
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<List<WorkOrderDto>> GetQueueAsync(Guid callerId, string role)
    {
        using var request = CreateRequest(HttpMethod.Get, "/api/workorders/pending-approvals", role, callerId);
        using var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return await response.Content.ReadFromJsonAsync<List<WorkOrderDto>>(TestJsonOptions) ?? [];
    }

    private async Task<HttpResponseMessage> DecideAsync(Guid workOrderId, string action, Guid callerId, string role)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"/api/workorders/{workOrderId}/{action}",
            role,
            callerId);
        request.Content = JsonContent.Create(new { comment = "Checked on the floor" });

        return await client.SendAsync(request);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string role, Guid userId)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        return request;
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

    private async Task<WorkOrder> SeedPendingAsync(Guid createdBy, string title)
    {
        var workOrder = new WorkOrder(title, "Symptom", "Equipment-" + Guid.NewGuid().ToString("N")[..6], createdBy.ToString());
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out and tag out", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, createdBy.ToString());
        workOrder.SubmitForApproval(createdBy.ToString());

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipFlowDbContext>();
        dbContext.WorkOrders.Add(workOrder);
        await dbContext.SaveChangesAsync();
        return workOrder;
    }
}
