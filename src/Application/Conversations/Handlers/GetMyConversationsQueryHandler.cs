using EquipFlow.Application.Conversations.Queries;
using EquipFlow.Application.Conversations.Queries.Dtos;
using EquipFlow.Application.Conversations.Ports;
using MediatR;

namespace EquipFlow.Application.Conversations.Handlers;

public sealed class GetMyConversationsQueryHandler(IConversationRepository repository)
    : IRequestHandler<GetMyConversationsQuery, IReadOnlyList<ConversationSummaryDto>>
{
    public async Task<IReadOnlyList<ConversationSummaryDto>> Handle(GetMyConversationsQuery request, CancellationToken cancellationToken)
    {
        return await repository.GetByUserIdAsync(request.UserId, cancellationToken);
    }
}
