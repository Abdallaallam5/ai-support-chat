using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Abstractions;

// Repository pattern: the Application layer depends on these abstractions only.
// The EF Core implementations live in the Infrastructure layer.

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
}

public record ConversationQuery(
    ConversationStatus? Status,
    string? Search,
    int Page,
    int PageSize);

public interface IConversationRepository
{
    /// <summary>Tracked load (for updates), includes Customer and AssignedAdmin.</summary>
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Fresh, untracked read of the current status (used to re-check state after a slow AI call).</summary>
    Task<ConversationStatus?> GetCurrentStatusAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Conversation>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<(IReadOnlyList<Conversation> Items, int Total)> SearchAsync(ConversationQuery query, CancellationToken ct = default);
    Task<IReadOnlyDictionary<ConversationStatus, int>> CountByStatusAsync(CancellationToken ct = default);
    Task AddAsync(Conversation conversation, CancellationToken ct = default);
}

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken ct = default);
    Task<IReadOnlyList<Message>> GetByConversationAsync(Guid conversationId, CancellationToken ct = default);

    /// <summary>The last <paramref name="take"/> messages, returned in chronological order.</summary>
    Task<IReadOnlyList<Message>> GetRecentAsync(Guid conversationId, int take, CancellationToken ct = default);
}

public interface IUnitOfWork
{

    Task SaveChangesAsync(CancellationToken ct = default);
}
