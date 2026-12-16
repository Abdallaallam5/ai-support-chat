namespace SupportDesk.Domain.Enums;

public enum UserRole
{
    Customer = 1,
    Admin = 2
}

/// <summary>
/// The conversation state machine. Exactly one party may respond in each state:
/// AiActive    -> the AI replies.
/// NeedsReply  -> the AI escalated; nobody replies until an admin takes over.
/// HumanActive -> the assigned admin replies; the AI is silent.
/// Ended       -> closed, no new messages.
/// </summary>
public enum ConversationStatus
{
    AiActive = 1,
    NeedsReply = 2,
    HumanActive = 3,
    Ended = 4
}

public enum SenderType
{
    Customer = 1,
    Ai = 2,
    Admin = 3,
    System = 4
}
