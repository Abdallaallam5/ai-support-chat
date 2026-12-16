using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Common;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Mapping;
using SupportDesk.Application.Messaging;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Services;

/// <summary>Admin dashboard use cases: monitor, take over, reply, return to AI, close.</summary>
public interface IAdminConversationService
{
    Task<PagedResult<ConversationSummaryDto>> SearchAsync(ConversationStatus? status, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<StatusCountsDto> GetStatusCountsAsync(CancellationToken ct = default);
    Task<ConversationDetailsDto> GetByIdAsync(Guid conversationId, CancellationToken ct = default);
    Task<ConversationSummaryDto> TakeOverAsync(Guid adminId, Guid conversationId, CancellationToken ct = default);
    Task<MessageDto> ReplyAsync(Guid adminId, Guid conversationId, string content, CancellationToken ct = default);
    Task<ConversationSummaryDto> ReturnToAiAsync(Guid adminId, Guid conversationId, CancellationToken ct = default);
    Task<ConversationSummaryDto> CloseAsync(Guid adminId, Guid conversationId, CancellationToken ct = default);
}

public class AdminConversationService : IAdminConversationService
{
    private const int MaxPageSize = 100;

    private readonly IConversationRepository _conversations;
    private readonly IMessageRepository _messages;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IMessageFactory _messageFactory;
    private readonly IChatNotifier _notifier;

    public AdminConversationService(
        IConversationRepository conversations,
        IMessageRepository messages,
        IUserRepository users,
        IUnitOfWork uow,
        IMessageFactory messageFactory,
        IChatNotifier notifier)
    {
        _conversations = conversations;
        _messages = messages;
        _users = users;
        _uow = uow;
        _messageFactory = messageFactory;
        _notifier = notifier;
    }

    public async Task<PagedResult<ConversationSummaryDto>> SearchAsync(
        ConversationStatus? status, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await _conversations.SearchAsync(new ConversationQuery(status, search, page, pageSize), ct);
        return new PagedResult<ConversationSummaryDto>(items.Select(c => c.ToSummaryDto()).ToList(), page, pageSize, total);
    }

    public async Task<StatusCountsDto> GetStatusCountsAsync(CancellationToken ct = default)
    {
        var counts = await _conversations.CountByStatusAsync(ct);
        int Get(ConversationStatus s) => counts.TryGetValue(s, out var n) ? n : 0;
        return new StatusCountsDto(
            Get(ConversationStatus.AiActive), Get(ConversationStatus.NeedsReply),
            Get(ConversationStatus.HumanActive), Get(ConversationStatus.Ended));
    }

    public async Task<ConversationDetailsDto> GetByIdAsync(Guid conversationId, CancellationToken ct = default)
    {
        var conversation = await LoadAsync(conversationId, ct);
        var messages = await _messages.GetByConversationAsync(conversationId, ct);
        return new ConversationDetailsDto(conversation.ToSummaryDto(), messages.Select(m => m.ToDto()).ToList());
    }

    public async Task<ConversationSummaryDto> TakeOverAsync(Guid adminId, Guid conversationId, CancellationToken ct = default)
    {
        var admin = await LoadAdminAsync(adminId, ct);
        var conversation = await LoadAsync(conversationId, ct);

        if (conversation.Status == ConversationStatus.HumanActive && conversation.AssignedAdminId == adminId)
            return conversation.ToSummaryDto(); // already mine, nothing to do

        conversation.TakeOver(admin); // AI stops responding from this point
        return await SaveWithSystemMessageAsync(conversation, $"{admin.FullName} from Acme support joined the conversation.", ct);
    }

    public async Task<MessageDto> ReplyAsync(Guid adminId, Guid conversationId, string content, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new BadRequestException("Message content is required.");

        var admin = await LoadAdminAsync(adminId, ct);
        var conversation = await LoadAsync(conversationId, ct);
        conversation.EnsureAdminCanReply(adminId);

        var message = _messageFactory.FromAdmin(conversation, adminId, content);
        await _messages.AddAsync(message, ct);
        conversation.RegisterMessage(message);
        await _uow.SaveChangesAsync(ct);

        var dto = message.ToDto(admin.FullName);
        await _notifier.MessageCreatedAsync(conversation.CustomerId, dto, ct);
        await _notifier.ConversationUpdatedAsync(conversation.CustomerId, conversation.ToSummaryDto(), ct);
        return dto;
    }

    public async Task<ConversationSummaryDto> ReturnToAiAsync(Guid adminId, Guid conversationId, CancellationToken ct = default)
    {
        _ = await LoadAdminAsync(adminId, ct);
        var conversation = await LoadAsync(conversationId, ct);

        conversation.ReturnToAi(adminId);
        return await SaveWithSystemMessageAsync(conversation, "The conversation was transferred back to the AI assistant.", ct);
    }

    public async Task<ConversationSummaryDto> CloseAsync(Guid adminId, Guid conversationId, CancellationToken ct = default)
    {
        var admin = await LoadAdminAsync(adminId, ct);
        var conversation = await LoadAsync(conversationId, ct);

        conversation.End();
        return await SaveWithSystemMessageAsync(conversation, $"The conversation was closed by {admin.FullName}.", ct);
    }

    private async Task<ConversationSummaryDto> SaveWithSystemMessageAsync(Conversation conversation, string text, CancellationToken ct)
    {
        var system = _messageFactory.System(conversation, text);
        await _messages.AddAsync(system, ct);
        conversation.RegisterMessage(system);
        await _uow.SaveChangesAsync(ct); // rowversion check: fails if someone else changed the conversation meanwhile

        var summary = conversation.ToSummaryDto();
        await _notifier.MessageCreatedAsync(conversation.CustomerId, system.ToDto(), ct);
        await _notifier.ConversationUpdatedAsync(conversation.CustomerId, summary, ct);
        return summary;
    }

    private async Task<Conversation> LoadAsync(Guid id, CancellationToken ct) =>
        await _conversations.GetByIdAsync(id, ct) ?? throw new NotFoundException("Conversation not found.");

    private async Task<User> LoadAdminAsync(Guid adminId, CancellationToken ct)
    {
        var admin = await _users.GetByIdAsync(adminId, ct);
        if (admin is null || !admin.IsAdmin) throw new NotFoundException("Admin not found.");
        return admin;
    }
}
