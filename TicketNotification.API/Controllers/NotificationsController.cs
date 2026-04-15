using Microsoft.AspNetCore.Mvc;
using TicketNotification.Application.Abstractions;

namespace TicketNotification.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Produces("application/json")]
public sealed class NotificationsController(ITicketNotificationService service) : ControllerBase
{
    /// <summary>
    /// Triggers a global retry sweep — redelivers every Failed notification
    /// that has not yet exhausted its 3-attempt retry budget.
    /// </summary>
    /// <response code="200">Retry sweep completed.</response>
    [HttpPost("retry")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RetryFailed(CancellationToken cancellationToken)
    {
        await service.RetryFailedNotificationsAsync(cancellationToken);
        return Ok(new { message = "Retry sweep completed." });
    }
}