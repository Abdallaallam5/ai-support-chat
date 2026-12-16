using Microsoft.EntityFrameworkCore;
using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Common;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        _db.Users.AnyAsync(u => u.Email == email, ct);

    public async Task AddAsync(User user, CancellationToken ct = default) =>
        await _db.Users.AddAsync(user, ct);
}

public class ConversationRepository : IConversationRepository
{
    private readonly AppDbContext _db;
    public ConversationRepository(AppDbContext db) => _db = db;

    public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Conversations
            .Include(c => c.Customer)
            .Include(c => c.AssignedAdmin)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<ConversationStatus?> GetCurrentStatusAsync(Guid id, CancellationToken ct = default) =>
        _db.Conversations
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => (ConversationStatus?)c.Status)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Conversation>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        await _db.Conversations
            .AsNoTracking()
            .Include(c => c.Customer)
            .Include(c => c.AssignedAdmin)
            .Where(c => c.CustomerId == customerId)
            .OrderByDescending(c => c.LastMessageAt)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<Conversation> Items, int Total)> SearchAsync(ConversationQuery query, CancellationToken ct = default)
    {
        var q = _db.Conversations.AsNoTracking().AsQueryable();

        if (query.Status is { } status)
            q = q.Where(c => c.Status == status);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c =>
                c.Title.Contains(s) ||
                (c.LastMessagePreview != null && c.LastMessagePreview.Contains(s)) ||
                c.Customer!.FullName.Contains(s) ||
                c.Customer!.Email.Contains(s));
        }

        var total = await q.CountAsync(ct);

        var items = await q
            .Include(c => c.Customer)
            .Include(c => c.AssignedAdmin)
            .OrderByDescending(c => c.LastMessageAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyDictionary<ConversationStatus, int>> CountByStatusAsync(CancellationToken ct = default) =>
        await _db.Conversations
            .AsNoTracking()
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);

    public async Task AddAsync(Conversation conversation, CancellationToken ct = default) =>
        await _db.Conversations.AddAsync(conversation, ct);
}

public class MessageRepository : IMessageRepository
{
    private readonly AppDbContext _db;
    public MessageRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(Message message, CancellationToken ct = default) =>
        await _db.Messages.AddAsync(message, ct);

    public async Task<IReadOnlyList<Message>> GetByConversationAsync(Guid conversationId, CancellationToken ct = default) =>
        await _db.Messages
            .AsNoTracking()
            .Include(m => m.SenderUser)
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Message>> GetRecentAsync(Guid conversationId, int take, CancellationToken ct = default)
    {
        var latestFirst = await _db.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .ToListAsync(ct);

        latestFirst.Reverse();
        return latestFirst;
    }
}

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    public UnitOfWork(AppDbContext db) => _db = db;

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException(
                "The conversation was updated by someone else. Please reload and try again.");
        }
    }
}
