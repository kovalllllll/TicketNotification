using FluentAssertions;
using Moq;
using TicketNotification.Application.Abstractions;
using TicketNotification.Application.Services;
using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Tests.Application;

public sealed class TicketNotificationServiceTests
{
    private readonly Mock<ITicketRepository> _repositoryMock = new();
    private readonly Mock<INotificationGateway> _gatewayMock = new();
    private readonly TicketNotificationService _sut;

    public TicketNotificationServiceTests()
    {
        _sut = new TicketNotificationService(_repositoryMock.Object, _gatewayMock.Object);

        _repositoryMock
            .Setup(r => r.UpdateNotificationsAsync(
                It.IsAny<IEnumerable<Notification>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Notification MakePendingNotification(Guid ticketId) =>
        new(ticketId, NotificationChannel.Sms);

    private static Notification MakeFailedNotification(Guid ticketId)
    {
        var n = new Notification(ticketId, NotificationChannel.Push);
        n.MarkAsInProgress();
        n.MarkAsFailed("previous failure");
        return n;
    }

    // ── TEST 5 ────────────────────────────────────────────────────────────────

    [Fact(DisplayName =
        "Test 5 — RetryFailedNotificationsAsync only retries Failed notifications returned by the repository")]
    public async Task RetryFailedNotificationsAsync_ShouldOnlyProcessEligibleFailedNotifications()
    {
        // Arrange
        var ticketId = Guid.NewGuid();
        var failedNotification = MakeFailedNotification(ticketId);

        _repositoryMock
            .Setup(r => r.GetNotificationsToRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { failedNotification });

        _gatewayMock
            .Setup(g => g.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _sut.RetryFailedNotificationsAsync();

        // Assert
        _gatewayMock.Verify(
            g => g.SendAsync(failedNotification, It.IsAny<CancellationToken>()),
            Times.Once,
            "only the one Failed notification should be dispatched");

        _repositoryMock.Verify(
            r => r.GetNotificationsToRetryAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── TEST 6 ────────────────────────────────────────────────────────────────

    [Fact(DisplayName =
        "Test 6 — RetryFailedNotificationsAsync never calls the gateway when all notifications are Sent")]
    public async Task RetryFailedNotificationsAsync_WhenAllNotificationsAreSent_ShouldNeverCallGateway()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetNotificationsToRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        // Act
        await _sut.RetryFailedNotificationsAsync();

        // Assert
        _gatewayMock.Verify(
            g => g.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "Sent notifications have no retry budget and must be excluded entirely");
    }

    // ── TEST 8a ───────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Test 8a — When INotificationGateway.SendAsync returns true, the notification is marked Sent")]
    public async Task NotifyTicketAsync_WhenGatewaySucceeds_ShouldMarkNotificationAsSent()
    {
        // Arrange
        var ticket = new Ticket("Server is down", TicketPriority.High);
        var notification = MakePendingNotification(ticket.Id);

        SetupTicketAndNotifications(ticket, notification);

        _gatewayMock
            .Setup(g => g.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var captured = CaptureUpdatedNotifications();

        // Act
        await _sut.NotifyTicketAsync(ticket.Id);

        // Assert — FluentAssertions chains keep 'because:' — that is correct here
        captured.Should().HaveCount(1);

        var updated = captured.Single();
        updated.Status.Should().Be(NotificationStatus.Sent,
            because: "a true return from the gateway means delivery succeeded");

        updated.LastError.Should().BeNull(
            because: "MarkAsSent clears any previous error");

        _gatewayMock.Verify(
            g => g.SendAsync(notification, It.IsAny<CancellationToken>()),
            Times.Once,
            "SendAsync must be called exactly once for the pending notification");
    }

    // ── TEST 8b ───────────────────────────────────────────────────────────────

    [Fact(DisplayName =
        "Test 8b — When INotificationGateway.SendAsync returns false, the notification is marked Failed")]
    public async Task NotifyTicketAsync_WhenGatewayFails_ShouldMarkNotificationAsFailed()
    {
        // Arrange
        var ticket = new Ticket("Payment error", TicketPriority.Medium);
        var notification = MakePendingNotification(ticket.Id);

        SetupTicketAndNotifications(ticket, notification);

        _gatewayMock
            .Setup(g => g.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var captured = CaptureUpdatedNotifications();

        // Act
        await _sut.NotifyTicketAsync(ticket.Id);

        // Assert
        captured.Should().HaveCount(1);

        var updated = captured.Single();
        updated.Status.Should().Be(NotificationStatus.Failed,
            because: "a false return from the gateway means delivery failed");

        updated.LastError.Should().NotBeNullOrWhiteSpace(
            because: "the service records an error message when the gateway returns false");

        _gatewayMock.Verify(
            g => g.SendAsync(notification, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private void SetupTicketAndNotifications(Ticket ticket, params Notification[] notifications)
    {
        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        _repositoryMock
            .Setup(r => r.GetNotificationsByTicketIdAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notifications.ToList());
    }

    private List<Notification> CaptureUpdatedNotifications()
    {
        var captured = new List<Notification>();

        _repositoryMock
            .Setup(r => r.UpdateNotificationsAsync(
                It.IsAny<IEnumerable<Notification>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<Notification>, CancellationToken>((batch, _) => captured.AddRange(batch))
            .Returns(Task.CompletedTask);

        return captured;
    }
}