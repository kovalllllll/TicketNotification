namespace TicketNotification.Application.Models;

public sealed record TicketWithNotificationsModel(TicketModel Ticket, IReadOnlyList<NotificationModel> Notifications);