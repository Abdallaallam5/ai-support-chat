using Microsoft.AspNetCore.SignalR;
using SupportDesk.Application.Abstractions;
using SupportDesk.Application.DTOs;

namespace SupportDesk.Api.Hubs;

/// <summary>SignalR implementation of IChatNotifier. Real-time failures never break the HTTP request.</summary>
public class SignalRChatNotifier : IChatNotifier
{
    private readonly IHubContext<ChatHub> _hub;
    private readonly ILogger<SignalRChatNotifier> _logger;

    public SignalRChatNotifier(IHubContext<ChatHub> hub, ILogger<SignalRChatNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task MessageCreatedAsync(Guid customerId, MessageDto message, CancellationToken ct = default) =>
        SendAsync(customerId, "MessageCreated", message, ct);

    public Task ConversationUpdatedAsync(Guid customerId, ConversationSummaryDto conversation, CancellationToken ct = default) =>
        SendAsync(customerId, "ConversationUpdated", conversation, ct);

    public Task AiTypingAsync(Guid customerId, Guid conversationId, bool isTyping, CancellationToken ct = default) =>
        SendAsync(customerId, "AiTyping", new { conversationId, isTyping }, ct);

    private async Task SendAsync(Guid customerId, string method, object payload, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.User(customerId.ToString()).SendAsync(method, payload, ct);
            await _hub.Clients.Group(ChatHub.AdminsGroup).SendAsync(method, payload, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR notification {Method} failed", method);
        }
    }
}
