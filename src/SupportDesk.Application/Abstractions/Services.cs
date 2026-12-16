using SupportDesk.Application.DTOs;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate(User user);
}

/// <summary>Role of a message sent to the LLM (maps to Ollama "system" / "user" / "assistant").</summary>
public enum AiChatRole { System, User, Assistant }

public record AiChatMessage(AiChatRole Role, string Content);

/// <summary>Abstraction over the LLM provider (Ollama today, replaceable later).</summary>
public interface IAiChatClient
{
    Task<string> CompleteAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken ct = default);

    /// <summary>True when the AI server is reachable and the configured model is installed.</summary>
    Task<AiHealth> CheckHealthAsync(CancellationToken ct = default);
}

public record AiHealth(bool ServerReachable, bool ModelAvailable, string Model, string? Error = null);

/// <summary>Queue of conversations waiting for an AI reply (processed by a background worker).</summary>
public interface IAiReplyQueue
{
    ValueTask EnqueueAsync(Guid conversationId, CancellationToken ct = default);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct);
}

/// <summary>Real-time notifications (implemented with SignalR in the API layer).</summary>
public interface IChatNotifier
{
    Task MessageCreatedAsync(Guid customerId, MessageDto message, CancellationToken ct = default);
    Task ConversationUpdatedAsync(Guid customerId, ConversationSummaryDto conversation, CancellationToken ct = default);
    Task AiTypingAsync(Guid customerId, Guid conversationId, bool isTyping, CancellationToken ct = default);
}
