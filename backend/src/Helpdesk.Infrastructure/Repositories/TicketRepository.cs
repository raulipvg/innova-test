using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Repositories;

public sealed class TicketRepository(HelpdeskDbContext db) : ITicketRepository
{
    public async Task<User> GetOrCreateUserAsync(
        string subject,
        string? email,
        string? displayName,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(value => value.Subject == subject, cancellationToken);
        if (user is not null)
            return user;

        user = new User(Guid.NewGuid(), subject, email, displayName);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }
        catch (DbUpdateException)
        {
            db.Entry(user).State = EntityState.Detached;
            var existing = await db.Users.SingleOrDefaultAsync(value => value.Subject == subject, cancellationToken);
            if (existing is null)
                throw;
            return existing;
        }
    }

    public async Task<(IReadOnlyList<TicketListItem> Items, int TotalCount)> ListAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var tickets = db.Tickets.AsNoTracking();
        if (status is not null)
            tickets = tickets.Where(ticket => ticket.Status == status);
        if (priority is not null)
            tickets = tickets.Where(ticket => ticket.Priority == priority);
        if (query is not null)
        {
            var pattern = EscapeLike(query) + "%";
            tickets = tickets.Where(ticket =>
                EF.Functions.Like(ticket.Title, pattern, "~") ||
                EF.Functions.Like(EF.Property<string>(ticket, "DescriptionPrefix"), pattern, "~"));
        }

        var totalCount = await tickets.CountAsync(cancellationToken);
        var items = await tickets
            .OrderByDescending(ticket => ticket.CreatedAt)
            .ThenByDescending(ticket => ticket.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ticket => new TicketListItem(ticket.Id, ticket.Title, ticket.Priority, ticket.Status, ticket.CreatedAt))
            .ToArrayAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Tickets.AsNoTracking().Include(ticket => ticket.Creator)
            .FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);

    public async Task AddAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        string title,
        string description,
        TicketPriority priority,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var updated = await db.Tickets
            .Where(value => value.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(value => value.Title, title)
                .SetProperty(value => value.Description, description)
                .SetProperty(value => value.Priority, priority)
                .SetProperty(value => value.UpdatedAt, updatedAt), cancellationToken);
        return updated == 1;
    }

    public async Task<TicketStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Tickets.AsNoTracking()
            .Where(ticket => ticket.Id == id)
            .Select(ticket => (TicketStatus?)ticket.Status)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> TryChangeStatusAsync(
        Guid id,
        TicketStatus expected,
        TicketStatus next,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var changed = await db.Tickets
            .Where(ticket => ticket.Id == id && ticket.Status == expected)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(ticket => ticket.Status, next)
                .SetProperty(ticket => ticket.UpdatedAt, updatedAt), cancellationToken);
        return changed == 1;
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Tickets.AsNoTracking().AnyAsync(ticket => ticket.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken) =>
        await db.Comments.AsNoTracking()
            .Include(comment => comment.Creator)
            .Where(comment => comment.TicketId == ticketId)
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToArrayAsync(cancellationToken);

    public async Task AddCommentAsync(Comment comment, CancellationToken cancellationToken)
    {
        db.Comments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string EscapeLike(string value) =>
        value.Replace("~", "~~", StringComparison.Ordinal)
            .Replace("%", "~%", StringComparison.Ordinal)
            .Replace("_", "~_", StringComparison.Ordinal)
            .Replace("[", "~[", StringComparison.Ordinal);
}
