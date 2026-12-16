using SupportDesk.Application.DTOs;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Application.Mapping;

/// <summary>Small hand-written mapper — no need for AutoMapper in a project this size.</summary>
public static class Mapper
{
    public static UserDto ToDto(this User u) => new(u.Id, u.FullName, u.Email, u.Role);

    public static MessageDto ToDto(this Message m, string? senderName = null) => new(
        m.Id, m.ConversationId, m.SenderType, m.SenderUserId,
        senderName ?? m.SenderUser?.FullName,
        m.Content, m.CreatedAt);

    public static ConversationSummaryDto ToSummaryDto(this Conversation c) => new(
        c.Id, c.Title, c.Status, c.CustomerId, c.Customer?.FullName,
        c.AssignedAdminId, c.AssignedAdmin?.FullName, c.LastMessagePreview,
        c.CreatedAt, c.LastMessageAt, c.EndedAt);
}
