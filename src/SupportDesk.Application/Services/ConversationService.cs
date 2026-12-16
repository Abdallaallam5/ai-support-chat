using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Common;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Mapping;
using SupportDesk.Application.Messaging;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Services;

/// <summary>Customer-side use cases: create conversations, chat, end a conversation.</summary>
public interface IConversationService
{
    Task<ConversationDetailsDto> CreateAsync(Guid customerId, CreateConversationRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ConversationSummaryDto>> GetMineAsync(Guid customerId, CancellationToken ct = default);
    Task<ConversationDetailsDto> GetMineByIdAsync(Guid customerId, Guid conversationId, CancellationToken ct = default);
    Task<MessageDto> SendMessageAsync(Guid customerId, Guid conversationId, string content, CancellationToken ct = default);
    Task<ConversationSummaryDto> EndAsync(Guid customerId, Guid conversationId, CancellationToken ct = default);
    Task<ConversationSummaryDto> RequestHumanAsync(Guid customerId, Guid conversationId, CancellationToken ct = default);
}

public class ConversationService : IConversationService
{
    private readonly IConversationRepository _conversations;
    private readonly IMessageRepository _messages;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IMessageFactory _messageFactory;
    private readonly IReplyStrategyResolver _strategies;
    private readonly IChatNotifier _notifier;

    public ConversationService(
        IConversationRepository conversations,
        IMessageRepository messages,
        IUserRepository users,
        IUnitOfWork uow,
        IMessageFactory messageFactory,
        IReplyStrategyResolver strategies,
        IChatNotifier notifier)
    {
        _conversations = conversations;
        _messages = messages;
        _users = users;
        _uow = uow;
        _messageFactory = messageFactory;
        _strategies = strategies;
        _notifier = notifier;
    }

    public async Task<ConversationDetailsDto> CreateAsync(Guid customerId, CreateConversationRequest request, CancellationToken ct = default)
    {
        var customer = await _users.GetByIdAsync(customerId, ct) ?? throw new NotFoundException("User not found.");

        var conversation = new Conversation(customerId, request.Title);
        await _conversations.AddAsync(conversation, ct);
        await _uow.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(request.InitialMessage))
            await SendMessageAsync(customerId, conversation.Id, request.InitialMessage, ct);
        else
            await _notifier.ConversationUpdatedAsync(customerId,
                conversation.ToSummaryDto() with { CustomerName = customer.FullName }, ct);

        return await GetMineByIdAsync(customerId, conversation.Id, ct);
    }

    public async Task<IReadOnlyList<ConversationSummaryDto>> GetMineAsync(Guid customerId, CancellationToken ct = default)
    {
        var list = await _conversations.GetByCustomerAsync(customerId, ct);
        return list.Select(c => c.ToSummaryDto()).ToList();
    }

    public async Task<ConversationDetailsDto> GetMineByIdAsync(Guid customerId, Guid conversationId, CancellationToken ct = default)
    {
        var conversation = await LoadOwnedAsync(customerId, conversationId, ct);
        var messages = await _messages.GetByConversationAsync(conversationId, ct);
        return new ConversationDetailsDto(conversation.ToSummaryDto(), messages.Select(m => m.ToDto()).ToList());
    }

    public async Task<MessageDto> SendMessageAsync(Guid customerId, Guid conversationId, string content, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new BadRequestException("Message content is required.");

        var conversation = await LoadOwnedAsync(customerId, conversationId, ct);
        conversation.EnsureCustomerCanSend();

        var message = _messageFactory.FromCustomer(conversation, customerId, content);
        await _messages.AddAsync(message, ct);
        conversation.SetTitleIfDefault(message.Content);
        conversation.RegisterMessage(message);
        await _uow.SaveChangesAsync(ct);

        var dto = message.ToDto(conversation.Customer?.FullName);
        await _notifier.MessageCreatedAsync(customerId, dto, ct);
        await _notifier.ConversationUpdatedAsync(customerId, conversation.ToSummaryDto(), ct);

        // Strategy decides who answers: AI (queued) or a human (AI stays silent).
        await _strategies.Resolve(conversation.Status).OnCustomerMessageAsync(conversation, ct);

        return dto;
    }

    public async Task<ConversationSummaryDto> EndAsync(Guid customerId, Guid conversationId, CancellationToken ct = default)
    {
        var conversation = await LoadOwnedAsync(customerId, conversationId, ct);
        conversation.End();
        return await SaveWithSystemMessageAsync(conversation, "The customer ended the conversation.", ct);
    }

    private const string HumanRequestedText = "The customer asked to talk to a support agent. A specialist will join shortly.";

    public async Task<ConversationSummaryDto> RequestHumanAsync(Guid customerId, Guid conversationId, CancellationToken ct = default)
    {
        var conversation = await LoadOwnedAsync(customerId, conversationId, ct);
        if (!conversation.RequestHuman())
            return conversation.ToSummaryDto(); // already waiting for / talking to a human

        return await SaveWithSystemMessageAsync(conversation, HumanRequestedText, ct);
    }

    private async Task<ConversationSummaryDto> SaveWithSystemMessageAsync(Conversation conversation, string text, CancellationToken ct)
    {
        var system = _messageFactory.System(conversation, text);
        await _messages.AddAsync(system, ct);
        conversation.RegisterMessage(system);
        await _uow.SaveChangesAsync(ct);

        var summary = conversation.ToSummaryDto();
        await _notifier.MessageCreatedAsync(conversation.CustomerId, system.ToDto(), ct);
        await _notifier.ConversationUpdatedAsync(conversation.CustomerId, summary, ct);
        return summary;
    }

    /// <summary>Customers can only see their own conversations; others return 404 (not 403) to avoid leaking ids.</summary>
    private async Task<Conversation> LoadOwnedAsync(Guid customerId, Guid conversationId, CancellationToken ct)
    {
        var conversation = await _conversations.GetByIdAsync(conversationId, ct);
        if (conversation is null || conversation.CustomerId != customerId)
            throw new NotFoundException("Conversation not found.");
        return conversation;
    }
}
