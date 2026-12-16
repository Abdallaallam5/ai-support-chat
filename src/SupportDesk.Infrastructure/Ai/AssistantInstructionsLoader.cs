using System.Text;
using SupportDesk.Application.Ai;

namespace SupportDesk.Infrastructure.Ai;

/// <summary>
/// Builds the assistant's system instructions once at startup:
///   1. the main prompt file (Prompts/support-assistant.md)
///   2. every *.md file of the knowledge base folder (Knowledge/), in alphabetical order.
/// Edit those files and restart the API to change what the assistant knows. No code changes needed.
/// </summary>
public static class AssistantInstructionsLoader
{
    public static void Load(ChatSettings settings)
    {
        var builder = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(settings.SystemPromptFile))
        {
            var promptPath = Resolve(settings.SystemPromptFile);
            if (!File.Exists(promptPath))
                throw new FileNotFoundException($"Chat:SystemPromptFile not found: {promptPath}");
            builder.AppendLine(File.ReadAllText(promptPath).Trim());
        }
        else if (!string.IsNullOrWhiteSpace(settings.SystemPrompt))
        {
            builder.AppendLine(settings.SystemPrompt.Trim());
        }

        if (!string.IsNullOrWhiteSpace(settings.KnowledgeFolder))
        {
            var folder = Resolve(settings.KnowledgeFolder);
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException($"Chat:KnowledgeFolder not found: {folder}");

            var files = Directory.GetFiles(folder, "*.md").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
            if (files.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("# ACME KNOWLEDGE BASE");
                builder.AppendLine("Use this information for anything specific to Acme and its ERP. " +
                                   "Text marked [NOT AVAILABLE YET] means Acme has not provided that information: " +
                                   "treat it as unknown, do not guess, and offer to transfer the customer to a support specialist.");

                foreach (var file in files)
                {
                    builder.AppendLine();
                    builder.AppendLine($"<!-- source: {Path.GetFileName(file)} -->");
                    builder.AppendLine(File.ReadAllText(file).Trim());
                }
            }
        }

        var result = builder.ToString().Trim();
        settings.SystemPrompt = result.Length > 0 ? result : null;
    }

    private static string Resolve(string path) =>
        Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
}
