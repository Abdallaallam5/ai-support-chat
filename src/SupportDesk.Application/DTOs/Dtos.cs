using System.ComponentModel.DataAnnotations;
using SupportDesk.Domain.Enums;

namespace SupportDesk.Application.DTOs;

// ---------- Auth ----------

public record RegisterRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserDto(Guid Id, string FullName, string Email, UserRole Role);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

// ---------- Conversations ----------

public record CreateConversationRequest(
    [StringLength(150)] string? Title,
    [StringLength(4000)] string? InitialMessage);

public record SendMessageRequest(
    [Required, StringLength(4000, MinimumLength = 1)] string Content);

public record MessageDto(
    Guid Id,
    Guid ConversationId,
    SenderType SenderType,
    Guid? SenderUserId,
    string? SenderName,
    string Content,
    DateTime CreatedAt);

public record ConversationSummaryDto(
    Guid Id,
    string Title,
    ConversationStatus Status,
    Guid CustomerId,
    string? CustomerName,
    Guid? AssignedAdminId,
    string? AssignedAdminName,
    string? LastMessagePreview,
    DateTime CreatedAt,
    DateTime LastMessageAt,
    DateTime? EndedAt);
//conv in detail(message , who talking)
////{
//  "conversation": {
//    "id": "123",
//    "title": "مشكلة في الطلب",
//    "status": "HumanActive",
//    "customerName": "Ahmed",
//    "assignedAdminName": "Mohamed"
//  },
//  "messages": [
//    {
//      "senderType": "Customer",
//      "content": "الطلب لسه موصلش",
//      "createdAt": "2026-11-25T09:00:00"
//    },
//    {
//    "senderType": "Admin",
//      "content": "هنراجع الطلب لحضرتك",
//      "createdAt": "2026-11-25T09:05:00"
//    },
//    {
//    "senderType": "Customer",
//      "content": "شكراً",
//      "createdAt": "2026-11-25T09:10:00"
//    }
//  ]
//}//


public record ConversationDetailsDto(
    ConversationSummaryDto Conversation,
    IReadOnlyList<MessageDto> Messages);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record StatusCountsDto(int AiActive, int NeedsReply, int HumanActive, int Ended);
