using System.Collections.Concurrent;
using TicketNotification.Application.Abstractions;
using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Infrastructure.Persistence;

public sealed class InMemoryTicketRepository : ITicketRepository
{
    private const int MaxRetryAttempts = 3;

    private readonly ConcurrentDictionary<Guid, Ticket> _tickets = new();
    private readonly ConcurrentDictionary<Guid, Notification> _notifications = new();

    public Task SaveTicketAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        _tickets[ticket.Id] = ticket;
        return Task.CompletedTask;
    }

    public Task SaveNotificationsAsync(IEnumerable<Notification> notifications,
        CancellationToken cancellationToken = default)
    {
        foreach (var notification in notifications.ToList())
            _notifications[notification.Id] = notification;

        return Task.CompletedTask;
    }

    public Task UpdateNotificationsAsync(IEnumerable<Notification> notifications,
        CancellationToken cancellationToken = default)
    {
        foreach (var notification in notifications.ToList())
        {
            _notifications.AddOrUpdate(
                key: notification.Id,
                addValue: notification,
                updateValueFactory: (_, _) => notification);
        }

        return Task.CompletedTask;
    }

    public Task<Ticket?> GetTicketByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _tickets.TryGetValue(id, out var ticket);
        return Task.FromResult(ticket);
    }

    public Task<IReadOnlyList<Notification>> GetNotificationsByTicketIdAsync(Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Notification> result = _notifications.Values
            .Where(n => n.TicketId == ticketId)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<Notification>> GetNotificationsToRetryAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Notification> result = _notifications.Values
            .Where(n => n is { Status: NotificationStatus.Failed, Attempts: < MaxRetryAttempts })
            .ToList();

        return Task.FromResult(result);
    }
}