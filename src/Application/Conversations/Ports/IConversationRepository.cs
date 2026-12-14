using EquipFlow.Domain.Entities;
using EquipFlow.Application.Conversations.Queries.Dtos;

namespace EquipFlow.Application.Conversations.Ports;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(Guid conversationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConversationSummaryDto>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task AddAsync(Conversation conversation, CancellationToken cancellationToken = default);
    void AddMessage(ConversationMessage message); 
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
