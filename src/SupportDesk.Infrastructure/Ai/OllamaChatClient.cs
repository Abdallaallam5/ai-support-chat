using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportDesk.Application.Abstractions;

namespace SupportDesk.Infrastructure.Ai;

/// <summary>Bound from the "Ollama" section. Registered once as options (singleton).</summary>
public class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>Name of the model created from our Modelfile: ollama create supportdesk -f Modelfile</summary>
    public string Model { get; set; } = "supportdesk";

    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>How long Ollama keeps the model loaded in memory between requests (e.g. "10m").</summary>
    public string KeepAlive { get; set; } = "10m";

    /// <summary>
    /// For "thinking" models (qwen3, deepseek-r1): false = answer directly without a reasoning phase.
    /// Leave null for models that don't support thinking (the field is then not sent).
    /// </summary>
    public bool? Think { get; set; }
}

/// <summary>
/// Typed HttpClient for the Ollama REST API. The HttpClient instance is created and pooled by
/// IHttpClientFactory (Factory pattern) — avoids socket exhaustion and stale DNS of "new HttpClient()".
/// </summary>
public class OllamaChatClient : IAiChatClient
{
    private readonly HttpClient _http;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaChatClient> _logger;

    public OllamaChatClient(HttpClient http, IOptions<OllamaOptions> options, ILogger<OllamaChatClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken ct = default)
    {
        var request = new OllamaChatRequest(
            _options.Model,
            messages.Select(m => new OllamaMessage(ToRole(m.Role), m.Content)).ToList(),
            Stream: false,
            KeepAlive: _options.KeepAlive,
            Think: _options.Think);

        // Serialize up-front so the request has a Content-Length (no chunked encoding).
        using var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("api/chat", content, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Ollama returned {(int)response.StatusCode}: {body}");
        }

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken: ct);
        // Thinking models may still put their reasoning inside <think>...</think> — never show it to the customer.
        var reply = ThinkBlock.Replace(result?.Message?.Content ?? string.Empty, string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(reply))
            throw new InvalidOperationException("Ollama returned an empty response.");

        _logger.LogDebug("Ollama replied in {Duration} ms", result!.TotalDuration / 1_000_000);
        return reply;
    }

    public async Task<AiHealth> CheckHealthAsync(CancellationToken ct = default)
    {
        try
        {
            var tags = await _http.GetFromJsonAsync<OllamaTagsResponse>("api/tags", ct);
            var installed = tags?.Models?.Any(m =>
                string.Equals(m.Name, _options.Model, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(m.Name, _options.Model + ":latest", StringComparison.OrdinalIgnoreCase)) ?? false;

            return new AiHealth(true, installed, _options.Model,
                installed ? null : $"Model '{_options.Model}' is not installed. Run: ollama create {_options.Model} -f Modelfile");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new AiHealth(false, false, _options.Model, ex.Message);
        }
    }

    private static readonly Regex ThinkBlock = new(@"<think>[\s\S]*?(</think>|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string ToRole(AiChatRole role) => role switch
    {
        AiChatRole.System => "system",
        AiChatRole.Assistant => "assistant",
        _ => "user"
    };

    // ----- Ollama API contracts (https://github.com/ollama/ollama/blob/main/docs/api.md) -----

    private record OllamaMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private record OllamaChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<OllamaMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("keep_alive")] string KeepAlive,
        [property: JsonPropertyName("think"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Think);

    private record OllamaChatResponse(
        [property: JsonPropertyName("message")] OllamaMessage? Message,
        [property: JsonPropertyName("done")] bool Done,
        [property: JsonPropertyName("total_duration")] long TotalDuration);

    private record OllamaTagsResponse(
        [property: JsonPropertyName("models")] IReadOnlyList<OllamaModelInfo>? Models);

    private record OllamaModelInfo(
        [property: JsonPropertyName("name")] string Name);
}
