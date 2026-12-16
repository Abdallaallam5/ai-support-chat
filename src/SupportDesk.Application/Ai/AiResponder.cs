using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Common;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Mapping;
using SupportDesk.Application.Messaging;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Ai;

public interface IAiResponder
{
    /// <summary>Generates and stores the AI reply for a conversation (called by the background worker).</summary>
    Task GenerateReplyAsync(Guid conversationId, CancellationToken ct = default);
}

public class AiResponder : IAiResponder
{
    private readonly IConversationRepository _conversations;
    private readonly IMessageRepository _messages;
    private readonly IUnitOfWork _uow;
    private readonly IAiChatClient _ai;
    private readonly IMessageFactory _messageFactory;
    private readonly IChatNotifier _notifier;
    private readonly ChatSettings _settings;
    private readonly ILogger<AiResponder> _logger;

    public AiResponder(
        IConversationRepository conversations,
        IMessageRepository messages,
        IUnitOfWork uow,
        IAiChatClient ai,
        IMessageFactory messageFactory,
        IChatNotifier notifier,
        IOptions<ChatSettings> settings,
        ILogger<AiResponder> logger)
    {
        _conversations = conversations;
        _messages = messages;
        _uow = uow;
        _ai = ai;
        _messageFactory = messageFactory;
        _notifier = notifier;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task GenerateReplyAsync(Guid conversationId, CancellationToken ct = default)
    {
        var conversation = await _conversations.GetByIdAsync(conversationId, ct);
        if (conversation is null || !conversation.CanAiRespond) return; // admin took over / ended before we started

        var history = await _messages.GetRecentAsync(conversationId, _settings.HistoryWindow, ct);

        // Several quick customer messages create several jobs: the first job answers all of them,
        // the next ones find that the last message is already an AI reply and stop here.
        var last = history.LastOrDefault(m => m.SenderType != SenderType.System);
        if (last?.SenderType != SenderType.Customer) return;

        string? aiText = null;
        await _notifier.AiTypingAsync(conversation.CustomerId, conversationId, true, ct);
        try
        {
            var prompt = new ChatPromptBuilder()
                .WithSystemInstructions(_settings.SystemPrompt)
                .WithSystemInstructions(_settings.AdditionalSystemPrompt)
                .WithCustomer(conversation.Customer?.FullName)
                .WithHistory(history)
                .Build();

            aiText = await _ai.CompleteAsync(prompt, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "AI call failed for conversation {ConversationId}", conversationId);
        }
        finally
        {
            await _notifier.AiTypingAsync(conversation.CustomerId, conversationId, false, CancellationToken.None);
        }

        // The AI call can take seconds: re-check the state from the database before writing anything.
        var currentStatus = await _conversations.GetCurrentStatusAsync(conversationId, ct);
        if (currentStatus != ConversationStatus.AiActive)
        {
            _logger.LogInformation("Discarding AI reply for {ConversationId}: status changed to {Status}.", conversationId, currentStatus);
            return;
        }

        var created = new List<Message>();

        if (aiText is null)
        {
            // AI unavailable -> don't leave the customer alone, hand the conversation to a human.
            conversation.Escalate();
            created.Add(_messageFactory.System(conversation, _settings.AiUnavailableReply));
        }
        else
        {
            var (escalate, cleanText) = EscalationDetector.Analyze(aiText);
            if (string.IsNullOrWhiteSpace(cleanText))
            {
                cleanText = _settings.EscalationReply;
                escalate = true; // an empty answer is treated as "could not help"
            }

            created.Add(_messageFactory.FromAi(conversation, cleanText));

            if (escalate)
            {
                conversation.Escalate();
                created.Add(_messageFactory.System(conversation, "The assistant escalated this conversation to a human support agent."));
            }
        }

        foreach (var m in created)
        {
            await _messages.AddAsync(m, ct);
            conversation.RegisterMessage(m);
        }

        try
        {
            // Rowversion check: if an admin took over (or anything changed) in the meantime, this save fails
            // and the AI reply is dropped — so the AI and an admin can never both answer.
            await _uow.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            _logger.LogInformation("Discarding AI reply for {ConversationId}: conversation changed concurrently.", conversationId);
            return;
        }

        foreach (var m in created)
            await _notifier.MessageCreatedAsync(conversation.CustomerId, m.ToDto(), ct);
        await _notifier.ConversationUpdatedAsync(conversation.CustomerId, conversation.ToSummaryDto(), ct);
    }
}
