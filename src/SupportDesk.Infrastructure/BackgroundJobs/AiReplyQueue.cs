using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SupportDesk.Application.Abstractions;
using SupportDesk.Application.Ai;

namespace SupportDesk.Infrastructure.BackgroundJobs;

/// <summary>
/// In-memory queue of conversations waiting for an AI reply.
/// Singleton: the API (producer) and the worker (consumer) must share the same instance.
/// The HTTP request returns immediately; the reply is pushed to the client via SignalR.
/// </summary>
public class AiReplyQueue : IAiReplyQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    public ValueTask EnqueueAsync(Guid conversationId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(conversationId, ct);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}

/// <summary>
/// Processes AI replies one at a time. Sequential processing keeps message order per conversation
/// and fits a local Ollama server, which usually serves one generation at a time anyway.
/// </summary>
public class AiReplyWorker : BackgroundService
{
    private readonly IAiReplyQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AiReplyWorker> _logger;

    public AiReplyWorker(IAiReplyQueue queue, IServiceScopeFactory scopeFactory, ILogger<AiReplyWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var conversationId in _queue.DequeueAllAsync(stoppingToken))
            {
                try
                {
                    // New scope per job: fresh DbContext, no state leaking between conversations.
                    using var scope = _scopeFactory.CreateScope();
                    var responder = scope.ServiceProvider.GetRequiredService<IAiResponder>();
                    await responder.GenerateReplyAsync(conversationId, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "Failed to process AI reply for conversation {ConversationId}", conversationId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // normal shutdown
        }
    }
}
