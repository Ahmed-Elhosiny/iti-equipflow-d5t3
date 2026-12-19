using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Budget.Queries;

/// <summary>
/// Loads the pending budget increase requests with the requester's username attached.
/// </summary>
/// <remarks>
/// The name is resolved here rather than left to the screen, so every consumer of this query gets a
/// request it can print. A request whose user record no longer exists keeps the identifier in the
/// name field rather than showing nothing.
/// </remarks>
public sealed class GetPendingBudgetRequestsQueryHandler(
    IBudgetIncreaseRequestRepository repository,
    IUserRepository users)
    : IRequestHandler<GetPendingBudgetRequestsQuery, IReadOnlyList<PendingBudgetRequestDto>>
{
    public async Task<IReadOnlyList<PendingBudgetRequestDto>> Handle(
        GetPendingBudgetRequestsQuery request,
        CancellationToken cancellationToken)
    {
        var pendingRequests = await repository.GetPendingAsync(cancellationToken);

        var usernames = new Dictionary<Guid, string>();
        var result = new List<PendingBudgetRequestDto>(pendingRequests.Count);

        foreach (var pending in pendingRequests)
        {
            if (!usernames.TryGetValue(pending.UserId, out var username))
            {
                var user = await users.GetByIdAsync(pending.UserId, cancellationToken);
                username = string.IsNullOrWhiteSpace(user?.Username)
                    ? pending.UserId.ToString()
                    : user!.Username;
                usernames[pending.UserId] = username;
            }

            result.Add(new PendingBudgetRequestDto(
                pending.Id,
                pending.UserId,
                username,
                pending.RequestedAmount,
                pending.Reason,
                pending.CreatedAt));
        }

        return result;
    }
}
