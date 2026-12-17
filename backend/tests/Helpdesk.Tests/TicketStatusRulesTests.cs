using Helpdesk.Domain.Enums;

namespace Helpdesk.Tests;

public sealed class TicketStatusRulesTests
{
    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.InProgress)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed)]
    public void Returns_only_the_next_status(TicketStatus current, TicketStatus expected)
    {
        Assert.True(TicketStatusRules.TryGetNext(current, out var next));
        Assert.Equal(expected, next);
    }

    [Fact]
    public void Closed_ticket_has_no_next_status()
    {
        Assert.False(TicketStatusRules.TryGetNext(TicketStatus.Closed, out var next));
        Assert.Equal(TicketStatus.Closed, next);
    }

    [Fact]
    public void Unknown_status_has_no_next_status()
    {
        Assert.False(TicketStatusRules.TryGetNext((TicketStatus)99, out var next));
        Assert.Equal((TicketStatus)99, next);
    }
}
