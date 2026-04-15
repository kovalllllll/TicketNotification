using TicketNotification.Application.Models;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Application.Abstractions;

public interface ITicketNotificationService
{
    Task<TicketModel> CreateTicketAsync(string title, TicketPriority priority,
        CancellationToken cancellationToken = default);

    Task NotifyTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task RetryFailedNotificationsAsync(CancellationToken cancellationToken = default);

    Task<TicketWithNotificationsModel> GetTicketWithNotificationsAsync(Guid ticketId,
        CancellationToken cancellationToken = default);
}