namespace Helpdesk.Application.Common;

public interface ICurrentUser
{
    string Subject { get; }
    string? Email { get; }
    string? DisplayName { get; }
}
