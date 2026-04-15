using System.ComponentModel.DataAnnotations;
using TicketNotification.Domain.Enums;

namespace TicketNotification.API.Requests;

public sealed record CreateTicketRequest(
    [Required(ErrorMessage = "Title is required.")]
    [MinLength(5, ErrorMessage = "Title must be at least 5 characters.")]
    string Title,
    TicketPriority Priority);