using System.Net;
using System.Net.Http.Json;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Conversations.Queries.Dtos;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class ConversationEndpointsTests : IClassFixture<EquipFlowWebApplicationFactory>
{
    private readonly EquipFlowWebApplicationFactory factory;
    private readonly HttpClient client;

    public ConversationEndpointsTests(EquipFlowWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetConversations_ReturnsMessageCountsAndOrdersByLastActivity()
    {
        var userId = Guid.NewGuid();
        var sender = factory.Services.GetRequiredService<ISender>();
        var olderConversationId = await sender.Send(
            new StartConversationCommand(userId.ToString(), "Older conversation"));

        await Task.Delay(TimeSpan.FromMilliseconds(10));
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/conversations", userId);
        createRequest.Content = JsonContent.Create(new { title = "Newer conversation" });
        using var createResponse = await client.SendAsync(createRequest);

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var newerConversationId = await createResponse.Content.ReadFromJsonAsync<Guid>();
        await AppendMessageAsync(sender, newerConversationId, userId, "First message");
        await AppendMessageAsync(sender, newerConversationId, userId, "Second message");

        using var initialListRequest = CreateRequest(HttpMethod.Get, "/api/conversations", userId);
        using var initialListResponse = await client.SendAsync(initialListRequest);

        initialListResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var initialConversations =
            await initialListResponse.Content.ReadFromJsonAsync<List<ConversationSummaryDto>>();
        initialConversations.Should().NotBeNull();
        initialConversations!.Single(conversation => conversation.Id == newerConversationId)
            .MessageCount.Should().Be(2);
        initialConversations[0].Id.Should().Be(newerConversationId);

        await AppendMessageAsync(sender, olderConversationId, userId, "Recent message");

        using var refreshedListRequest = CreateRequest(HttpMethod.Get, "/api/conversations", userId);
        using var refreshedListResponse = await client.SendAsync(refreshedListRequest);

        refreshedListResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshedConversations =
            await refreshedListResponse.Content.ReadFromJsonAsync<List<ConversationSummaryDto>>();
        refreshedConversations.Should().NotBeNull();
        refreshedConversations![0].Id.Should().Be(olderConversationId);
    }

    [Fact]
    public async Task GetConversations_NeverReturnsAnotherAccountsConversations()
    {
        var mine = Guid.NewGuid();
        var someoneElse = Guid.NewGuid();
        var sender = factory.Services.GetRequiredService<ISender>();
        var theirs = await sender.Send(
            new StartConversationCommand(someoneElse.ToString(), "Someone else's question"));

        using var request = CreateRequest(HttpMethod.Get, "/api/conversations", mine);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var conversations = await response.Content.ReadFromJsonAsync<List<ConversationSummaryDto>>();
        conversations.Should().NotBeNull();
        conversations!.Should().NotContain(conversation => conversation.Id == theirs);
    }

    private static async Task AppendMessageAsync(
        ISender sender,
        Guid conversationId,
        Guid userId,
        string content)
    {
        await sender.Send(new AppendConversationMessageCommand(
            conversationId,
            userId.ToString(),
            "user",
            content,
            null));
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, Guid userId)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(TestAuthHandler.RoleHeader, "Engineer");
        request.Headers.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        return request;
    }
}
