using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Application.Models;

public sealed record NotificationModel(
    Guid Id,
    Guid TicketId,
    NotificationChannel Channel,
    NotificationStatus Status,
    int Attempts,
    string? LastError,
    DateTimeOffset CreatedAt)
{
    public static NotificationModel FromDomain(Notification n) => new(
        n.Id,
        n.TicketId,
        n.Channel,
        n.Status,
        n.Attempts,
        n.LastError,
        n.CreatedAt);
}