using SupportDesk.Domain.Enums;
using SupportDesk.Domain.Exceptions;

namespace SupportDesk.Domain.Entities;


public class Conversation
{
    public const int MaxTitleLength = 150;
    public const int MaxPreviewLength = 200;

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public ConversationStatus Status { get; private set; }

    /// <summary>Admin who currently handles the conversation (only while HumanActive).</summary>
    public Guid? AssignedAdminId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime LastMessageAt { get; private set; }
    public string? LastMessagePreview { get; private set; }
    public DateTime? EndedAt { get; private set; }

    /// <summary>Optimistic concurrency token (SQL Server rowversion) — protects against two admins taking over at once.</summary>
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public User? Customer { get; private set; }
    public User? AssignedAdmin { get; private set; }

    private Conversation() { } // EF Core

    public Conversation(Guid customerId, string? title)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        Title = NormalizeTitle(title);
        Status = ConversationStatus.AiActive;
        CreatedAt = DateTime.UtcNow;
        LastMessageAt = CreatedAt;
    }

    public bool IsEnded => Status == ConversationStatus.Ended;
    public bool CanAiRespond => Status == ConversationStatus.AiActive;

    public void EnsureCustomerCanSend()
    {
        if (IsEnded) throw new DomainException("This conversation has ended. Please start a new conversation.");
    }

    public void EnsureAdminCanReply(Guid adminId)
    {
        if (Status != ConversationStatus.HumanActive)
            throw new DomainException("You must take over the conversation before replying.");
        if (AssignedAdminId != adminId)
            throw new DomainException("This conversation is handled by another admin.");
    }

    /// <summary>AI could not solve the issue -> wait for a human. The AI stops replying.</summary>
    public void Escalate()
    {
        if (Status != ConversationStatus.AiActive)
            throw new DomainException($"Only AI-active conversations can be escalated (current: {Status}).");
        Status = ConversationStatus.NeedsReply;
    }

    /// <summary>
    /// The customer asks for a human agent. The AI stops replying and admins see it in "Needs Reply".
    /// Returns false when nothing changed (already waiting for / talking to a human).
    /// </summary>
    public bool RequestHuman()
    {
        switch (Status)
        {
            case ConversationStatus.Ended:
                throw new DomainException("This conversation has ended. Please start a new conversation.");
            case ConversationStatus.NeedsReply:
            case ConversationStatus.HumanActive:
                return false;
        }

        Status = ConversationStatus.NeedsReply;
        return true;
    }

    public void TakeOver(User admin)
    {
        if (!admin.IsAdmin) throw new DomainException("Only admins can take over conversations.");
        var adminId = admin.Id;

        switch (Status)
        {
            case ConversationStatus.Ended:
                throw new DomainException("Cannot take over an ended conversation.");
            case ConversationStatus.HumanActive when AssignedAdminId == adminId:
                return; // idempotent
            case ConversationStatus.HumanActive:
                throw new DomainException("This conversation is already handled by another admin.");
        }

        Status = ConversationStatus.HumanActive;
        AssignedAdminId = adminId;
        AssignedAdmin = admin;
    }

    public void ReturnToAi(Guid adminId)
    {
        if (Status != ConversationStatus.HumanActive)
            throw new DomainException("Only conversations handled by a human can be returned to the AI.");
        if (AssignedAdminId != adminId)
            throw new DomainException("Only the assigned admin can return this conversation to the AI.");

        Status = ConversationStatus.AiActive;
        AssignedAdminId = null;
        AssignedAdmin = null;
    }

    public void End()
    {
        if (IsEnded) throw new DomainException("Conversation is already ended.");
        Status = ConversationStatus.Ended;
        AssignedAdminId = null;
        AssignedAdmin = null;
        EndedAt = DateTime.UtcNow;
    }

    /// <summary>Updates the denormalized "last message" info used by the admin dashboard list.</summary>
    public void RegisterMessage(Message message)
    {
        if (message.ConversationId != Id) throw new DomainException("Message does not belong to this conversation.");
        LastMessageAt = message.CreatedAt;
        LastMessagePreview = message.Content.Length <= MaxPreviewLength
            ? message.Content
            : message.Content[..(MaxPreviewLength - 3)] + "...";
    }

    /// <summary>Sets the title from the first customer message when the user did not provide one.</summary>
    public void SetTitleIfDefault(string firstMessage)
    {
        if (Title != DefaultTitle) return;
        Title = NormalizeTitle(firstMessage);
    }

    private const string DefaultTitle = "New conversation";

    private static string NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return DefaultTitle;
        var t = title.Trim().ReplaceLineEndings(" ");
        return t.Length <= MaxTitleLength ? t : t[..(MaxTitleLength - 3)] + "...";
    }
}
