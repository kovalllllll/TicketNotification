using Microsoft.AspNetCore.Mvc;
using TicketNotification.API.Requests;
using TicketNotification.Application.Abstractions;
using TicketNotification.Application.Models;

namespace TicketNotification.API.Controllers;

[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
public sealed class TicketsController(ITicketNotificationService service) : ControllerBase
{
    /// <summary>Creates a new ticket and seeds one Pending notification per channel.</summary>
    /// <response code="201">Ticket created successfully.</response>
    /// <response code="400">Title is missing or shorter than 5 characters.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TicketModel), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTicket(
        [FromBody] CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await service.CreateTicketAsync(
            request.Title, request.Priority, cancellationToken);

        return CreatedAtAction(nameof(GetTicket), new { id = ticket.Id }, ticket);
    }

    /// <summary>Dispatches all Pending (and retry-eligible Failed) notifications for the ticket.</summary>
    /// <response code="200">Dispatch completed (check notification statuses for individual outcomes).</response>
    /// <response code="404">Ticket not found.</response>
    [HttpPost("{id:guid}/notify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> NotifyTicket(
        Guid id,
        CancellationToken cancellationToken)
    {
        await service.NotifyTicketAsync(id, cancellationToken);
        return Ok(new { message = $"Notification dispatch completed for ticket '{id}'." });
    }

    /// <summary>Returns the ticket and the full history of its notifications.</summary>
    /// <response code="200">Ticket with notifications returned.</response>
    /// <response code="404">Ticket not found.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketWithNotificationsModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTicket(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await service.GetTicketWithNotificationsAsync(id, cancellationToken);
        return Ok(result);
    }
}