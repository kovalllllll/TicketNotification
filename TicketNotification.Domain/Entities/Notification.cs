using TicketNotification.Domain.Enums;

namespace TicketNotification.Domain.Entities;

public sealed class Notification
{
    private const int MaxAttempts = 3;

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public NotificationStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Notification(Guid ticketId, NotificationChannel channel)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        Channel = channel;
        Status = NotificationStatus.Pending;
        Attempts = 0;
        LastError = null;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkAsInProgress()
    {
        if (Status == NotificationStatus.Pending)
        {
            Attempts++;
            Status = NotificationStatus.InProgress;
            return;
        }

        if (Status == NotificationStatus.Failed)
        {
            if (Attempts >= MaxAttempts)
                throw new InvalidOperationException(
                    $"Cannot transition from {Status} to InProgress: " +
                    $"maximum retry limit of {MaxAttempts} attempts has been reached.");

            Attempts++;
            Status = NotificationStatus.InProgress;
            return;
        }

        throw new InvalidOperationException(
            $"Invalid transition: {Status} → InProgress. " +
            $"Allowed sources are Pending and Failed (with Attempts < {MaxAttempts}).");
    }

    public void MarkAsSent()
    {
        if (Status != NotificationStatus.InProgress)
            throw new InvalidOperationException(
                $"Invalid transition: {Status} → Sent. " +
                "Only an InProgress notification can be marked as Sent.");

        Status = NotificationStatus.Sent;
        LastError = null;
    }

    public void MarkAsFailed(string error)
    {
        if (Status != NotificationStatus.InProgress)
            throw new InvalidOperationException(
                $"Invalid transition: {Status} → Failed. " +
                "Only an InProgress notification can be marked as Failed.");

        Status = NotificationStatus.Failed;
        LastError = error;
    }
}