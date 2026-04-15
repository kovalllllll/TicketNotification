using FluentAssertions;
using TicketNotification.Domain.Entities;
using TicketNotification.Domain.Enums;

namespace TicketNotification.Tests.Domain;

/// <summary>
/// Test 7: domain invariant on Ticket.Title — enforced by the constructor.
/// </summary>
public sealed class TicketEntityTests
{
    // ─────────────────────────────────────────────────────────────────────────
    // TEST 7 — Title shorter than 5 characters throws ArgumentException
    // ─────────────────────────────────────────────────────────────────────────

    [Theory(DisplayName = "Test 7 — Ticket constructor rejects titles that are too short or empty")]
    [InlineData("")] // empty string
    [InlineData("   ")] // whitespace only
    [InlineData("Hi")] // 2 chars — below minimum
    [InlineData("Oops")] // 4 chars — one below minimum
    public void Constructor_WhenTitleIsTooShort_ShouldThrowArgumentException(string invalidTitle)
    {
        // Act
        Action createTicket = () => _ = new Ticket(invalidTitle, TicketPriority.Medium);

        // Assert
        createTicket.Should()
            .Throw<ArgumentException>(
                because: "a Ticket with a too-short title violates the domain invariant")
            .WithParameterName("title");
    }

    [Fact(DisplayName = "Test 7b — Ticket constructor accepts a title of exactly 5 characters")]
    public void Constructor_WhenTitleIsExactlyMinLength_ShouldSucceed()
    {
        // Act
        Action createTicket = () => _ = new Ticket("Login", TicketPriority.High);

        // Assert
        createTicket.Should().NotThrow(
            because: "5 characters is the accepted minimum length");
    }
}