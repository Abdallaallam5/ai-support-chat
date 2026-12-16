using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Abstractions;

namespace SupportDesk.Infrastructure.Ai;

/// <summary>
/// Bound from the "OpenAiCompatible" section. Works with any provider that exposes the
/// OpenAI Chat Completions API: Google Gemini, Groq, OpenAI, OpenRouter, ...
/// </summary>
public class OpenAiCompatibleOptions
{
    public const string SectionName = "OpenAiCompatible";

    /// <summary>
    /// Gemini: https://generativelanguage.googleapis.com/v1beta/openai/
    /// Groq:   https://api.groq.com/openai/v1/
    /// OpenAI: https://api.openai.com/v1/
    /// </summary>
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public string Model { get; set; } = "gemini-3.6-flash";

    /// <summary>Secret: keep it in user-secrets / environment variables, never in appsettings.json.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;

    public double Temperature { get; set; } = 0.3;

    /// <summary>Optional cap on the reply length. Leave null to use the provider default.</summary>
    public int? MaxTokens { get; set; }

    /// <summary>
    /// Optional "reasoning_effort" (none / low / medium / high) for thinking models.
    /// Gemini 3 models cannot turn thinking off, so "low" keeps them fast. Leave null for models without reasoning.
    /// </summary>
    public string? ReasoningEffort { get; set; } = "low";
}

/// <summary>
/// Adapter: translates our AiChatMessage list into an OpenAI-style /chat/completions request.
/// The HttpClient is created and pooled by IHttpClientFactory.
/// </summary>
public class OpenAiCompatibleChatClient : IAiChatClient
{
    private static readonly Regex ThinkBlock = new(@"<think>[\s\S]*?(</think>|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _http;
    private readonly OpenAiCompatibleOptions _options;
    private readonly ILogger<OpenAiCompatibleChatClient> _logger;

    public OpenAiCompatibleChatClient(HttpClient http, IOptions<OpenAiCompatibleOptions> options, ILogger<OpenAiCompatibleChatClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken ct = default)
    {
        var request = new ChatRequest(
            _options.Model,
            messages.Select(m => new ChatMessage(ToRole(m.Role), m.Content)).ToList(),
            _options.Temperature,
            _options.MaxTokens,
            string.IsNullOrWhiteSpace(_options.ReasoningEffort) ? null : _options.ReasoningEffort);

        using var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("chat/completions", content, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(DescribeError(response.StatusCode, body), null, response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken: ct);
        var choice = result?.Choices?.FirstOrDefault();
        var reply = ThinkBlock.Replace(choice?.Message?.Content ?? string.Empty, string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(reply))
            throw new InvalidOperationException($"The AI provider returned an empty reply (finish_reason: {choice?.FinishReason ?? "unknown"}).");

        if (result?.Usage is { } usage)
            _logger.LogDebug("AI reply used {Prompt} prompt + {Completion} completion tokens", usage.PromptTokens, usage.CompletionTokens);

        return reply;
    }

    public async Task<AiHealth> CheckHealthAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync("models", ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new AiHealth(true, false, _options.Model, "The API key was rejected. Check OpenAiCompatible:ApiKey.");
            if (!response.IsSuccessStatusCode)
                return new AiHealth(true, false, _options.Model, $"Provider returned {(int)response.StatusCode}.");

            var list = await response.Content.ReadFromJsonAsync<ModelList>(cancellationToken: ct);
            var available = list?.Data?.Any(m => NormalizeId(m.Id) == NormalizeId(_options.Model)) ?? false;
            return new AiHealth(true, available, _options.Model,
                available ? null : $"Model '{_options.Model}' was not found for this API key.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new AiHealth(false, false, _options.Model, ex.Message);
        }
    }

    /// <summary>Gemini lists ids as "models/gemini-...", others as "gemini-..." / "llama-...".</summary>
    private static string NormalizeId(string? id) =>
        (id ?? string.Empty).Replace("models/", string.Empty, StringComparison.OrdinalIgnoreCase).Trim().ToLowerInvariant();

    private static string DescribeError(HttpStatusCode status, string body)
    {
        var shortBody = body.Length > 300 ? body[..300] : body;
        return status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"AI provider rejected the API key ({(int)status}).",
            HttpStatusCode.TooManyRequests => "AI provider rate limit reached (429). Try again later or upgrade the plan.",
            HttpStatusCode.NotFound => $"Model or endpoint not found (404). Check OpenAiCompatible:BaseUrl and Model. {shortBody}",
            _ => $"AI provider returned {(int)status}: {shortBody}",
        };
    }

    private static string ToRole(AiChatRole role) => role switch
    {
        AiChatRole.System => "system",
        AiChatRole.Assistant => "assistant",
        _ => "user",
    };

    // ----- OpenAI Chat Completions contracts -----

    private record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string? Content);

    private record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("temperature")] double Temperature,
        [property: JsonPropertyName("max_tokens"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? MaxTokens,
        [property: JsonPropertyName("reasoning_effort"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReasoningEffort);

    private record ChatChoice(
        [property: JsonPropertyName("message")] ChatMessage? Message,
        [property: JsonPropertyName("finish_reason")] string? FinishReason);

    private record ChatUsage(
        [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
        [property: JsonPropertyName("completion_tokens")] int CompletionTokens);

    private record ChatResponse(
        [property: JsonPropertyName("choices")] IReadOnlyList<ChatChoice>? Choices,
        [property: JsonPropertyName("usage")] ChatUsage? Usage);

    private record ModelInfo([property: JsonPropertyName("id")] string? Id);

    private record ModelList([property: JsonPropertyName("data")] IReadOnlyList<ModelInfo>? Data);

    /// <summary>Sets the Bearer header once per HttpClient (called from DI).</summary>
    public static void Configure(HttpClient client, OpenAiCompatibleOptions options)
    {
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
    }
}
