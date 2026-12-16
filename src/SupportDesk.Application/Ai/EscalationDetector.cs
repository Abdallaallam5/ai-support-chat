namespace SupportDesk.Application.Ai;

/// <summary>
/// The assistant instructions (Prompts/support-assistant.md) tell the model to put the token [ESCALATE] in its answer
/// when it cannot solve the problem. This class detects and strips it.
/// </summary>
public static class EscalationDetector
{
    public const string Token = "[ESCALATE]";

    public static (bool Escalate, string CleanText) Analyze(string aiReply)
    {
        if (string.IsNullOrWhiteSpace(aiReply)) return (false, string.Empty);

        var escalate = aiReply.Contains(Token, StringComparison.OrdinalIgnoreCase);
        var clean = escalate
            ? aiReply.Replace(Token, string.Empty, StringComparison.OrdinalIgnoreCase).Trim()
            : aiReply.Trim();

        return (escalate, clean);
    }
}
