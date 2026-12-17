using Helpdesk.Domain.Enums;

namespace Helpdesk.Domain.Entities;

public sealed class Ticket
{
    private Ticket() { }

    public Ticket(
        Guid id,
        string title,
        string description,
        TicketPriority priority,
        DateTimeOffset createdAt,
        User creator)
    {
        Id = id;
        Title = title;
        Description = description;
        Priority = priority;
        Status = TicketStatus.Open;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        CreatedBy = creator.Id;
        Creator = creator;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public User Creator { get; private set; } = null!;
    public ICollection<Comment> Comments { get; private set; } = new List<Comment>();

    public void Update(string title, string description, TicketPriority priority, DateTimeOffset updatedAt)
    {
        Title = title;
        Description = description;
        Priority = priority;
        UpdatedAt = updatedAt;
    }
}
