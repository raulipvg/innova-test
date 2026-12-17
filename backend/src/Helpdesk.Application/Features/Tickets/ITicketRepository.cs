using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Features.Tickets;

public interface ITicketRepository
{
    Task<User> GetOrCreateUserAsync(string subject, string? email, string? displayName, CancellationToken cancellationToken);
    Task<(IReadOnlyList<TicketListItem> Items, int TotalCount)> ListAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Ticket ticket, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Guid id, string title, string description, TicketPriority priority, DateTimeOffset updatedAt, CancellationToken cancellationToken);
    Task<TicketStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> TryChangeStatusAsync(Guid id, TicketStatus expected, TicketStatus next, DateTimeOffset updatedAt, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken);
    Task AddCommentAsync(Comment comment, CancellationToken cancellationToken);
}
