namespace SupportDesk.Application.Ai;

/// <summary>Bound from the "Chat" section of appsettings.json. Registered once (singleton options).</summary>
public class ChatSettings
{
    public const string SectionName = "Chat";

    /// <summary>How many previous messages are sent to the model as context.</summary>
    public int HistoryWindow { get; set; } = 20;

    /// <summary>
    /// Text file (relative to the API folder) with the assistant's main instructions.
    /// It is sent with EVERY request: when a request contains a system message, Ollama ignores the
    /// SYSTEM block of the Modelfile, so the API must always send the full instructions itself.
    /// </summary>
    public string? SystemPromptFile { get; set; } = "Prompts/support-assistant.md";

    /// <summary>Folder (relative to the API folder) with the company knowledge base: every *.md file is added to the instructions.</summary>
    public string? KnowledgeFolder { get; set; } = "Knowledge";

    /// <summary>The final instructions (prompt file + knowledge base), built once at startup.</summary>
    public string? SystemPrompt { get; set; }

    /// <summary>Optional extra instructions appended after the main ones.</summary>
    public string? AdditionalSystemPrompt { get; set; }

    public string EscalationReply { get; set; } =
        "I'll transfer you to one of our support specialists who can help you further. Please wait a moment.";

    public string AiUnavailableReply { get; set; } =
        "Our assistant is temporarily unavailable. A support specialist will reply to you shortly.";
}
