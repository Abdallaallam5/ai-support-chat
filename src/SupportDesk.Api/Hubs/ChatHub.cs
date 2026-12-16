using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Api.Hubs;

/// <summary>
/// Real-time channel (/hubs/chat). Clients only LISTEN here; sending goes through the REST API
/// so validation, authorization and state rules live in one place.
///
/// Server -> client events:
///   MessageCreated(MessageDto)
///   ConversationUpdated(ConversationSummaryDto)
///   AiTyping({ conversationId, isTyping })
///
/// Customers receive events for their own conversations (Clients.User).
/// Admins are added to the "admins" group and receive events for all conversations.
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    public const string AdminsGroup = "admins";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole(nameof(UserRole.Admin)) == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);

        await base.OnConnectedAsync();
    }
}
