namespace Helpdesk.Domain.Entities;

public sealed class Comment
{
    private Comment() { }

    public Comment(Guid id, Guid ticketId, string text, DateTimeOffset createdAt, User creator)
    {
        Id = id;
        TicketId = ticketId;
        Text = text;
        CreatedAt = createdAt;
        CreatedBy = creator.Id;
        Creator = creator;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public string Text { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public User Creator { get; private set; } = null!;
    public Ticket Ticket { get; private set; } = null!;
}
