using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Application.Models;

public sealed record TicketModel(
    Guid Id,
    string Title,
    TicketPriority Priority,
    DateTimeOffset CreatedAt)
{
    public static TicketModel FromDomain(Ticket ticket) => new(
        ticket.Id,
        ticket.Title,
        ticket.Priority,
        ticket.CreatedAt);
}