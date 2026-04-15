using Microsoft.Extensions.Logging;
using TicketNotification.Application.Abstractions;
using TicketNotification.Domain.Entities;

namespace TicketNotification.Infrastructure.Gateways;

public sealed class DummyNotificationGateway(ILogger<DummyNotificationGateway> logger) : INotificationGateway
{
    // 20 % failure rate — high enough to exercise the retry pipeline.
    private const double FailureRate = 0.20;

    private readonly Random _random = new();

    public async Task<bool> SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        // Simulate provider network latency: 50 – 250 ms
        var latency = _random.Next(50, 250);
        await Task.Delay(latency, cancellationToken);

        var success = _random.NextDouble() >= FailureRate;

        logger.LogInformation(
            "[DummyGateway] Channel={Channel} TicketId={TicketId} NotificationId={Id} " +
            "Attempt={Attempt} Latency={Latency}ms Result={Result}",
            notification.Channel,
            notification.TicketId,
            notification.Id,
            notification.Attempts,
            latency,
            success ? "Sent" : "Failed");

        return success;
    }
}