using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Messaging;

/// <summary>
/// Factory pattern: one place that knows how to create each kind of message
/// with the correct SenderType and sender id, so callers cannot mix them up
/// (e.g. an AI message with a user id, or an admin message without one).
/// </summary>
public interface IMessageFactory
{
    Message FromCustomer(Conversation conversation, Guid customerId, string content);
    Message FromAi(Conversation conversation, string content);
    Message FromAdmin(Conversation conversation, Guid adminId, string content);
    Message System(Conversation conversation, string content);
}

public class MessageFactory : IMessageFactory
{
    public Message FromCustomer(Conversation conversation, Guid customerId, string content)
        => Message.Create(conversation.Id, SenderType.Customer, customerId, content);

    public Message FromAi(Conversation conversation, string content)
        => Message.Create(conversation.Id, SenderType.Ai, null, content);

    public Message FromAdmin(Conversation conversation, Guid adminId, string content)
        => Message.Create(conversation.Id, SenderType.Admin, adminId, content);

    public Message System(Conversation conversation, string content)
        => Message.Create(conversation.Id, SenderType.System, null, content);
}
