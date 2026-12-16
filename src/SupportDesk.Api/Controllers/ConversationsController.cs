using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportDesk.Api.Infrastructure;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Services;

namespace SupportDesk.Api.Controllers;

/// <summary>Customer endpoints. A customer only sees and acts on their own conversations.</summary>
[ApiController]
[Route("api/conversations")]
[Authorize(Roles = "Customer")]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService _service;

    public ConversationsController(IConversationService service) => _service = service;

    [HttpPost]
    [ProducesResponseType<ConversationDetailsDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ConversationDetailsDto>> Create(CreateConversationRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Conversation.Id }, result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConversationSummaryDto>>> GetMine(CancellationToken ct) =>
        Ok(await _service.GetMineAsync(User.GetUserId(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDetailsDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _service.GetMineByIdAsync(User.GetUserId(), id, ct));

    /// <summary>
    /// Sends a customer message. Returns 202: the AI reply (if the AI is active) is generated in the
    /// background and delivered through SignalR ("MessageCreated").
    /// </summary>
    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<MessageDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MessageDto>> SendMessage(Guid id, SendMessageRequest request, CancellationToken ct) =>
        Accepted(await _service.SendMessageAsync(User.GetUserId(), id, request.Content, ct));

    /// <summary>Customer asks for a support agent. The AI stops replying (status -> NeedsReply). Only an admin can return it to the AI.</summary>
    [HttpPost("{id:guid}/request-human")]
    public async Task<ActionResult<ConversationSummaryDto>> RequestHuman(Guid id, CancellationToken ct) =>
        Ok(await _service.RequestHumanAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult<ConversationSummaryDto>> End(Guid id, CancellationToken ct) =>
        Ok(await _service.EndAsync(User.GetUserId(), id, ct));
}
