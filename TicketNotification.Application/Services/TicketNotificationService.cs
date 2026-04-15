using TicketNotification.Application.Abstractions;
using TicketNotification.Application.Models;
using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Application.Services;

public sealed class TicketNotificationService : ITicketNotificationService
{
    private readonly ITicketRepository _repository;
    private readonly INotificationGateway _gateway;

    public TicketNotificationService(
        ITicketRepository repository,
        INotificationGateway gateway)
    {
        _repository = repository;
        _gateway = gateway;
    }

    // -------------------------------------------------------------------------
    // 1. Create ticket + seed notifications
    // -------------------------------------------------------------------------

    public async Task<TicketModel> CreateTicketAsync(
        string title,
        TicketPriority priority,
        CancellationToken cancellationToken = default)
    {
        // Domain constructor validates Title (required, >= 5 chars).
        var ticket = new Ticket(title, priority);

        // One Pending notification per channel — driven by the enum values so
        // adding a new channel in the future automatically seeds it here.
        var notifications = Enum.GetValues<NotificationChannel>()
            .Select(channel => new Notification(ticket.Id, channel))
            .ToList();

        await _repository.SaveTicketAsync(ticket, cancellationToken);
        await _repository.SaveNotificationsAsync(notifications, cancellationToken);

        return TicketModel.FromDomain(ticket);
    }

    // -------------------------------------------------------------------------
    // 2. Dispatch notifications for a specific ticket
    // -------------------------------------------------------------------------

    public async Task NotifyTicketAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);

        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var all = await _repository.GetNotificationsByTicketIdAsync(ticketId, cancellationToken);

        // Eligible: Pending, or Failed but still within the retry budget.
        // The domain's MarkAsInProgress() enforces the same rule; filtering here
        // avoids attempting a transition we know will throw.
        var eligible = all
            .Where(n => n.Status == NotificationStatus.Pending ||
                        (n.Status == NotificationStatus.Failed && n.Attempts < 3))
            .ToList();

        await SendAndPersistAsync(eligible, cancellationToken);
    }

    // -------------------------------------------------------------------------
    // 3. Global retry sweep
    // -------------------------------------------------------------------------

    public async Task RetryFailedNotificationsAsync(
        CancellationToken cancellationToken = default)
    {
        // Repository already applies the same Failed + Attempts < 3 filter.
        var retryable = await _repository.GetNotificationsToRetryAsync(cancellationToken);

        await SendAndPersistAsync(retryable, cancellationToken);
    }

    // -------------------------------------------------------------------------
    // 4. Query — ticket + notifications
    // -------------------------------------------------------------------------

    public async Task<TicketWithNotificationsModel> GetTicketWithNotificationsAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);

        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var notifications = await _repository
            .GetNotificationsByTicketIdAsync(ticketId, cancellationToken);

        return new TicketWithNotificationsModel(
            TicketModel.FromDomain(ticket),
            notifications.Select(NotificationModel.FromDomain).ToList());
    }

    // -------------------------------------------------------------------------
    // Shared send-and-persist pipeline
    // -------------------------------------------------------------------------

    /// <summary>
    /// Each notification goes through the full state machine:
    ///   → MarkAsInProgress  (increments Attempts)
    ///   → Gateway.SendAsync
    ///   → MarkAsSent  OR  MarkAsFailed
    /// All mutations are committed to the repository in a single batch at the end.
    /// </summary>
    private async Task SendAndPersistAsync(
        IReadOnlyList<Notification> notifications,
        CancellationToken cancellationToken)
    {
        if (notifications.Count == 0)
            return;

        foreach (var notification in notifications)
        {
            // Domain method increments Attempts and enforces valid transitions.
            notification.MarkAsInProgress();

            try
            {
                var delivered = await _gateway.SendAsync(notification, cancellationToken);

                if (delivered)
                    notification.MarkAsSent();
                else
                    notification.MarkAsFailed(
                        "Gateway returned a non-successful response.");
            }
            catch (Exception ex)
            {
                // Treat any unhandled gateway exception as a failed delivery
                // so the notification stays retryable rather than crashing the loop.
                notification.MarkAsFailed($"Gateway threw an exception: {ex.Message}");
            }
        }

        // Single batch write — one round-trip regardless of notification count.
        await _repository.UpdateNotificationsAsync(notifications, cancellationToken);
    }
}