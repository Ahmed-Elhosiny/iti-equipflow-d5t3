using EquipFlow.Application.Conversations.Ports;
using EquipFlow.Application.Conversations.Queries.Dtos;
using EquipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

public sealed class ConversationRepository(EquipFlowDbContext context) : IConversationRepository
{
    public async Task<Conversation?> GetByIdAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await context.Conversations
            .AsTracking() // Ensure the entity is explicitly tracked for subsequent updates
            .Include(c => c.Messages.OrderBy(m => m.CreatedAtUtc))
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
    }

    public async Task<IReadOnlyList<ConversationSummaryDto>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await context.Conversations
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Select(c => new ConversationSummaryDto(
                c.Id,
                c.Title,
                c.UpdatedAtUtc,
                c.Messages.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        await context.Conversations.AddAsync(conversation, cancellationToken);
    }
     public void AddMessage(ConversationMessage message)
    {
        // Explicitly mark the new message as Added so EF Core doesn't mistake it 
        // for an existing entity due to its pre-assigned Guid.
        context.ConversationMessages.Add(message);
    }
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
