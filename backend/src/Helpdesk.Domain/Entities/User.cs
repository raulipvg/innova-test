namespace Helpdesk.Domain.Entities;

public sealed class User
{
    private User() { }

    public User(Guid id, string subject, string? email, string? displayName)
    {
        Id = id;
        Subject = subject;
        Email = email;
        DisplayName = displayName;
    }

    public Guid Id { get; private set; }
    public string Subject { get; private set; } = "";
    public string? Email { get; private set; }
    public string? DisplayName { get; private set; }
}
