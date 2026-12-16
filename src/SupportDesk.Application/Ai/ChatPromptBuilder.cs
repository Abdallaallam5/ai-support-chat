using SupportDesk.Application.Abstractions;
using SupportDesk.Domain.Entities;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.Ai;

/// <summary>
/// Builder pattern: assembles the list of messages sent to the LLM step by step
/// (system instructions -> customer context -> conversation history).
/// Keeps prompt-shaping logic out of the services and easy to unit test.
/// </summary>
public class ChatPromptBuilder
{
    private readonly List<string> _systemParts = new();
    private readonly List<AiChatMessage> _history = new();

    public ChatPromptBuilder WithSystemInstructions(string? instructions)
    {
        if (!string.IsNullOrWhiteSpace(instructions)) _systemParts.Add(instructions.Trim());
        return this;
    }

    public ChatPromptBuilder WithCustomer(string? customerName)
    {
        if (!string.IsNullOrWhiteSpace(customerName))
            _systemParts.Add($"## Current customer\nThe customer's name is {customerName.Trim()}. Greet them by their first name.");
        return this;
    }

    public ChatPromptBuilder WithHistory(IEnumerable<Message> messages)
    {
        foreach (var m in messages)
        {
            switch (m.SenderType)
            {
                case SenderType.Customer:
                    _history.Add(new AiChatMessage(AiChatRole.User, m.Content));
                    break;
                case SenderType.Ai:
                    _history.Add(new AiChatMessage(AiChatRole.Assistant, m.Content));
                    break;
                case SenderType.Admin:
                    // Replies written by a human agent are part of the support side of the conversation.
                    _history.Add(new AiChatMessage(AiChatRole.Assistant, $"[Human support agent]: {m.Content}"));
                    break;
                case SenderType.System:
                    // System events (take over, returned to AI...) are not shown to the model.
                    break;
            }
        }
        return this;
    }

    public IReadOnlyList<AiChatMessage> Build()
    {
        var result = new List<AiChatMessage>(_history.Count + 1);
        if (_systemParts.Count > 0)
            result.Add(new AiChatMessage(AiChatRole.System, string.Join("\n\n", _systemParts)));
        result.AddRange(_history);
        return result;
    }
}
