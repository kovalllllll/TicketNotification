using TicketNotification.Domain.Entities;

namespace TicketNotification.Application.Abstractions;

public interface ITicketRepository
{
    Task SaveTicketAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task SaveNotificationsAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default);

    Task UpdateNotificationsAsync(IEnumerable<Notification> notifications,
        CancellationToken cancellationToken = default);

    Task<Ticket?> GetTicketByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetNotificationsByTicketIdAsync(Guid ticketId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetNotificationsToRetryAsync(CancellationToken cancellationToken = default);
}