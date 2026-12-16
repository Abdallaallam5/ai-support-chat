using SupportDesk.Domain.Enums;

namespace SupportDesk.Domain.Entities;

public class Message
{
    public Guid Id { get; private set; }
    public Guid ConversationId { get; private set; }
    public SenderType SenderType { get; private set; }

    /// <summary>The user who sent the message (customer or admin). Null for AI and System messages.</summary>
    public Guid? SenderUserId { get; private set; }

    public string Content { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public User? SenderUser { get; private set; }

    private Message() { } // EF Core

    // Use Message.Create (called by MessageFactory in the Application layer).
    private Message(Guid conversationId, SenderType senderType, Guid? senderUserId, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Message content is required.", nameof(content));

        Id = Guid.NewGuid();
        ConversationId = conversationId;
        SenderType = senderType;
        SenderUserId = senderUserId;
        Content = content.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public static Message Create(Guid conversationId, SenderType senderType, Guid? senderUserId, string content)
        => new(conversationId, senderType, senderUserId, content);
}
