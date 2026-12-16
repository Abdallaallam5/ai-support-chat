using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportDesk.Api.Infrastructure;
using SupportDesk.Application.DTOs;
using SupportDesk.Application.Services;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Api.Controllers;

/// <summary>Admin dashboard endpoints.</summary>
[ApiController]
[Route("api/admin/conversations")]
[Authorize(Roles = "Admin")]
public class AdminConversationsController : ControllerBase
{
    private readonly IAdminConversationService _service;

    public AdminConversationsController(IAdminConversationService service) => _service = service;

    /// <summary>List conversations. Filter: ?status=AiActive|NeedsReply|HumanActive|Ended&amp;search=printer</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ConversationSummaryDto>>> Search(
        [FromQuery] ConversationStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _service.SearchAsync(status, search, page, pageSize, ct));

    /// <summary>Counters for the dashboard filter tabs.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<StatusCountsDto>> Stats(CancellationToken ct) =>
        Ok(await _service.GetStatusCountsAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDetailsDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _service.GetByIdAsync(id, ct));

    /// <summary>Admin takes over: the AI stops replying in this conversation.</summary>
    [HttpPost("{id:guid}/take-over")]
    public async Task<ActionResult<ConversationSummaryDto>> TakeOver(Guid id, CancellationToken ct) =>
        Ok(await _service.TakeOverAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<MessageDto>> Reply(Guid id, SendMessageRequest request, CancellationToken ct) =>
        Ok(await _service.ReplyAsync(User.GetUserId(), id, request.Content, ct));

    [HttpPost("{id:guid}/return-to-ai")]
    public async Task<ActionResult<ConversationSummaryDto>> ReturnToAi(Guid id, CancellationToken ct) =>
        Ok(await _service.ReturnToAiAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<ConversationSummaryDto>> Close(Guid id, CancellationToken ct) =>
        Ok(await _service.CloseAsync(User.GetUserId(), id, ct));
}
