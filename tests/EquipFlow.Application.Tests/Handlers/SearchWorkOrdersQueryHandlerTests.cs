using EquipFlow.Application.Tests.Fakes;
using EquipFlow.Application.WorkOrders.Queries;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Tests.Handlers;

/// <summary>
/// The fleet search handler owns the input rules: the page bounds, the date window, and turning
/// "me" or a user id into the id the store compares against. The filtering itself is the
/// repository's job and is exercised against a DbContext in the WebApi endpoint tests.
/// </summary>
public class SearchWorkOrdersQueryHandlerTests
{
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static (FakeWorkOrderRepository Repository, SearchWorkOrdersQueryHandler Handler) CreateHandler()
    {
        var repository = new FakeWorkOrderRepository();
        return (repository, new SearchWorkOrdersQueryHandler(repository, new FakeUserRepository()));
    }

    [Fact]
    public async Task HandleAsync_AppliesDefaultPagingAndNoFilters()
    {
        var (repository, handler) = CreateHandler();

        var result = await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString()));

        var criteria = repository.LastSearchCriteria;
        Assert.NotNull(criteria);
        Assert.Null(criteria!.Status);
        Assert.Null(criteria.Equipment);
        Assert.Null(criteria.CreatedByUserId);
        Assert.Null(criteria.DecidedByUserId);
        Assert.Null(criteria.CreatedFromInclusiveUtc);
        Assert.Null(criteria.CreatedToExclusiveUtc);
        Assert.Equal(1, criteria.Page);
        Assert.Equal(20, criteria.PageSize);
        Assert.Equal(1, result.Page);
        Assert.Equal(20, result.PageSize);
    }

    [Fact]
    public async Task HandleAsync_MapsTheMatchedOrdersAndTheTotalCount()
    {
        var (repository, handler) = CreateHandler();
        var first = new WorkOrder("First", "Symptom", "Pump-101", CallerId.ToString());
        var second = new WorkOrder("Second", "Symptom", "Pump-102", CallerId.ToString());
        repository.SearchResults.Add(first);
        repository.SearchResults.Add(second);
        repository.SearchTotalCount = 42;

        var result = await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), Page: 2, PageSize: 2));

        Assert.Equal(42, result.TotalCount);
        Assert.Equal(21, result.TotalPages);
        Assert.Equal(2, result.Page);
        Assert.Equal(new[] { first.Id, second.Id }, result.Items.Select(item => item.Id));
        Assert.Equal(new[] { "First", "Second" }, result.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task HandleAsync_ReportsZeroPages_WhenNothingMatched()
    {
        var (_, handler) = CreateHandler();

        var result = await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString()));

        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task HandleAsync_ResolvesMeToTheCaller_ForCreatedByAndDecidedBy()
    {
        var (repository, handler) = CreateHandler();

        await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), CreatedBy: "me", DecidedBy: "ME"));

        Assert.Equal(CallerId.ToString(), repository.LastSearchCriteria!.CreatedByUserId);
        Assert.Equal(CallerId.ToString(), repository.LastSearchCriteria!.DecidedByUserId);
    }

    [Fact]
    public async Task HandleAsync_CanonicalisesAUserId_SoAnUppercaseGuidStillMatches()
    {
        var (repository, handler) = CreateHandler();
        var other = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await handler.Handle(new SearchWorkOrdersQuery(
            CallerId.ToString(),
            CreatedBy: other.ToString().ToUpperInvariant()));

        Assert.Equal(other.ToString(), repository.LastSearchCriteria!.CreatedByUserId);
    }

    [Fact]
    public async Task HandleAsync_RejectsACreatedByThatIsNeitherAUserIdNorMe()
    {
        var (_, handler) = CreateHandler();

        var act = () => handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), CreatedBy: "the technician"));

        var exception = await Assert.ThrowsAsync<ArgumentException>(act);
        Assert.Contains("createdBy", exception.Message);
    }

    [Fact]
    public async Task HandleAsync_RejectsADecidedByThatIsNeitherAUserIdNorMe()
    {
        var (_, handler) = CreateHandler();

        var act = () => handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), DecidedBy: "someone"));

        var exception = await Assert.ThrowsAsync<ArgumentException>(act);
        Assert.Contains("decidedBy", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task HandleAsync_RejectsAPageBelowOne(int page)
    {
        var (_, handler) = CreateHandler();

        var act = () => handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), Page: page));

        await Assert.ThrowsAsync<ArgumentException>(act);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task HandleAsync_RejectsAPageSizeOutsideOneToAHundred(int pageSize)
    {
        var (_, handler) = CreateHandler();

        var act = () => handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), PageSize: pageSize));

        await Assert.ThrowsAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task HandleAsync_AcceptsTheLargestAllowedPageSize()
    {
        var (repository, handler) = CreateHandler();

        await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), PageSize: 100));

        Assert.Equal(100, repository.LastSearchCriteria!.PageSize);
    }

    [Fact]
    public async Task HandleAsync_RejectsADateWindowThatEndsBeforeItStarts()
    {
        var (_, handler) = CreateHandler();
        var from = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);

        var act = () => handler.Handle(new SearchWorkOrdersQuery(
            CallerId.ToString(),
            CreatedFrom: from,
            CreatedToExclusive: to));

        await Assert.ThrowsAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task HandleAsync_TrimsTheEquipmentFragment_AndTreatsWhitespaceAsNoFilter()
    {
        var (repository, handler) = CreateHandler();

        await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), Equipment: "  Pump-101  "));
        Assert.Equal("Pump-101", repository.LastSearchCriteria!.Equipment);

        await handler.Handle(new SearchWorkOrdersQuery(CallerId.ToString(), Equipment: "   "));
        Assert.Null(repository.LastSearchCriteria!.Equipment);
    }

    [Fact]
    public async Task HandleAsync_PassesTheStatusAndDateWindowThrough()
    {
        var (repository, handler) = CreateHandler();
        var from = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);

        await handler.Handle(new SearchWorkOrdersQuery(
            CallerId.ToString(),
            Status: WorkOrderStatus.Approved,
            CreatedFrom: from,
            CreatedToExclusive: to));

        var criteria = repository.LastSearchCriteria!;
        Assert.Equal(WorkOrderStatus.Approved, criteria.Status);
        Assert.Equal(from, criteria.CreatedFromInclusiveUtc);
        Assert.Equal(to, criteria.CreatedToExclusiveUtc);
    }
}
