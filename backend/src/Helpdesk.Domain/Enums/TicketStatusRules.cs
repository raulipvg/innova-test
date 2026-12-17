namespace Helpdesk.Domain.Enums;

public static class TicketStatusRules
{
    public static bool TryGetNext(TicketStatus current, out TicketStatus next)
    {
        if (current is TicketStatus.Closed)
        {
            next = current;
            return false;
        }

        next = current switch
        {
            TicketStatus.Open => TicketStatus.InProgress,
            TicketStatus.InProgress => TicketStatus.Resolved,
            TicketStatus.Resolved => TicketStatus.Closed,
            _ => current
        };
        return current is TicketStatus.Open or TicketStatus.InProgress or TicketStatus.Resolved;
    }
}
