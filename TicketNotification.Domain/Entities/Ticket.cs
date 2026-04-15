using TicketNotification.Domain.Enums;

namespace TicketNotification.Domain.Entities;

public sealed class Ticket
{
    private const int MinTitleLength = 5;

    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public TicketPriority Priority { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Ticket(string title, TicketPriority priority)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required and cannot be empty or whitespace.", nameof(title));

        if (title.Trim().Length < MinTitleLength)
            throw new ArgumentException(
                $"Title must be at least {MinTitleLength} characters long.", nameof(title));

        Id = Guid.NewGuid();
        Title = title.Trim();
        Priority = priority;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}