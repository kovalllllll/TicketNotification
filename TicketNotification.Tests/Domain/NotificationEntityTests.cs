using FluentAssertions;
using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Tests.Domain;

/// <summary>
/// Tests 1-4: pure domain logic — no mocks needed, no I/O.
/// Each test exercises the state machine rules enforced inside the
/// Notification entity.
/// </summary>
public sealed class NotificationEntityTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    /// Creates a fresh Notification in the Pending state.
    private static Notification CreatePendingNotification() =>
        new(Guid.NewGuid(), NotificationChannel.Email);

    /// Advances a Pending notification all the way to Failed (1 attempt spent).
    private static Notification CreateFailedNotification()
    {
        var n = CreatePendingNotification();
        n.MarkAsInProgress();
        n.MarkAsFailed("simulated failure");
        return n;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TEST 1 — Valid lifecycle: Pending → InProgress → Sent
    // ─────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Test 1 — Pending → InProgress → Sent transitions succeed")]
    public void MarkAsInProgress_ThenMarkAsSent_ShouldProduceCorrectFinalState()
    {
        // Arrange
        var notification = CreatePendingNotification();

        // Act
        notification.MarkAsInProgress();
        notification.MarkAsSent();

        // Assert
        notification.Status.Should().Be(NotificationStatus.Sent,
            because: "a successful delivery ends in the Sent terminal state");

        notification.Attempts.Should().Be(1,
            because: "MarkAsInProgress increments Attempts exactly once");

        notification.LastError.Should().BeNull(
            because: "MarkAsSent explicitly clears any previous error");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TEST 2 — Invalid transition: Sent → Failed must be forbidden
    // ─────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Test 2 — Transitioning from Sent to Failed throws InvalidOperationException")]
    public void MarkAsFailed_WhenStatusIsSent_ShouldThrowInvalidOperationException()
    {
        // Arrange — bring the notification to the Sent terminal state
        var notification = CreatePendingNotification();
        notification.MarkAsInProgress();
        notification.MarkAsSent();

        // Act
        Action attemptInvalidTransition = () => notification.MarkAsFailed("late error");

        // Assert
        attemptInvalidTransition.Should()
            .Throw<InvalidOperationException>(
                because: "the Sent state is terminal — no further transitions are allowed")
            .WithMessage("*Sent*");

        notification.Status.Should().Be(NotificationStatus.Sent,
            because: "a failed transition must not mutate the entity");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TEST 3 — Retry increments Attempts
    // ─────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Test 3 — Failed → InProgress increments the Attempts counter")]
    public void MarkAsInProgress_WhenPreviouslyFailed_ShouldIncrementAttempts()
    {
        // Arrange — notification has already consumed one attempt
        var notification = CreateFailedNotification();
        var attemptsBeforeRetry = notification.Attempts; // should be 1

        // Act
        notification.MarkAsInProgress();

        // Assert
        notification.Attempts.Should().Be(attemptsBeforeRetry + 1,
            because: "each call to MarkAsInProgress must increment the counter by exactly 1");

        notification.Status.Should().Be(NotificationStatus.InProgress,
            because: "a valid Failed → InProgress transition must update the status");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TEST 4 — Retry is blocked after 3 attempts
    // ─────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Test 4 — MarkAsInProgress throws when Attempts already equals 3")]
    public void MarkAsInProgress_WhenAttemptsEqualsMaxRetry_ShouldThrowInvalidOperationException()
    {
        // Arrange — exhaust all three retry attempts
        var notification = CreatePendingNotification();

        notification.MarkAsInProgress();
        notification.MarkAsFailed("error 1"); // Attempts = 1
        notification.MarkAsInProgress();
        notification.MarkAsFailed("error 2"); // Attempts = 2
        notification.MarkAsInProgress();
        notification.MarkAsFailed("error 3"); // Attempts = 3

        notification.Attempts.Should().Be(3, because: "pre-condition: three attempts are spent");
        notification.Status.Should().Be(NotificationStatus.Failed);

        // Act — fourth attempt must be refused by the domain
        Action fourthAttempt = () => notification.MarkAsInProgress();

        // Assert
        fourthAttempt.Should()
            .Throw<InvalidOperationException>(
                because: "the retry budget of 3 is exhausted")
            .WithMessage("*maximum retry*");
    }
}