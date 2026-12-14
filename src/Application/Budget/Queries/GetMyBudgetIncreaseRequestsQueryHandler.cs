using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Budget.Queries;

public sealed class GetMyBudgetIncreaseRequestsQueryHandler(IBudgetIncreaseRequestRepository repository)
    : IRequestHandler<GetMyBudgetIncreaseRequestsQuery, IReadOnlyList<MyBudgetIncreaseRequestDto>>
{
    public async Task<IReadOnlyList<MyBudgetIncreaseRequestDto>> Handle(
        GetMyBudgetIncreaseRequestsQuery request,
        CancellationToken cancellationToken)
    {
        var requests = await repository.GetByUserIdAsync(request.UserId, cancellationToken);

        return requests
            .Select(r => new MyBudgetIncreaseRequestDto(
                r.Id,
                r.RequestedAmount,
                r.Reason,
                r.Status.ToString(),
                r.CreatedAt,
                r.ReviewedAt))
            .ToList();
    }
}
