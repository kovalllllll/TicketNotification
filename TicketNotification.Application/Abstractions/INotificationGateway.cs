using TicketNotification.Domain.Entities;

namespace TicketNotification.Application.Abstractions;

public interface INotificationGateway
{
    Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default);
}