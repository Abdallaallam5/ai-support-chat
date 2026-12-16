using Microsoft.Extensions.Logging;
using SupportDesk.Application.Abstractions;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Messaging;

/// <summary>
/// Strategy pattern: decides WHO answers a new customer message, based on the conversation state.
/// Adding a new state/behavior means adding a strategy, not editing a big if/else in the service.
/// </summary>
public interface IReplyStrategy
{
    bool AppliesTo(ConversationStatus status);
    Task OnCustomerMessageAsync(Conversation conversation, CancellationToken ct = default);
}

/// <summary>AiActive: queue the conversation so the background worker generates the AI reply.</summary>
public class AiReplyStrategy : IReplyStrategy
{
    private readonly IAiReplyQueue _queue;

    public AiReplyStrategy(IAiReplyQueue queue) => _queue = queue;

    public bool AppliesTo(ConversationStatus status) => status == ConversationStatus.AiActive;

    public Task OnCustomerMessageAsync(Conversation conversation, CancellationToken ct = default)
        => _queue.EnqueueAsync(conversation.Id, ct).AsTask();
}

/// <summary>
/// NeedsReply / HumanActive: the AI must stay silent. Nothing is generated —
/// the message has already been pushed to the admins in real time by the service.
/// </summary>
public class HumanReplyStrategy : IReplyStrategy
{
    private readonly ILogger<HumanReplyStrategy> _logger;

    public HumanReplyStrategy(ILogger<HumanReplyStrategy> logger) => _logger = logger;

    public bool AppliesTo(ConversationStatus status) =>
        status is ConversationStatus.NeedsReply or ConversationStatus.HumanActive;

    public Task OnCustomerMessageAsync(Conversation conversation, CancellationToken ct = default)
    {
        _logger.LogInformation("Conversation {ConversationId} is {Status}; waiting for a human reply.",
            conversation.Id, conversation.Status);
        return Task.CompletedTask;
    }
}
//================
public interface IReplyStrategyResolver
{
    IReplyStrategy Resolve(ConversationStatus status);
}

public class ReplyStrategyResolver : IReplyStrategyResolver
{
    private readonly IEnumerable<IReplyStrategy> _strategies;

    public ReplyStrategyResolver(IEnumerable<IReplyStrategy> strategies) => _strategies = strategies;

    public IReplyStrategy Resolve(ConversationStatus status) =>
        _strategies.FirstOrDefault(s => s.AppliesTo(status))
        ?? throw new InvalidOperationException($"No reply strategy registered for status {status}.");
}
