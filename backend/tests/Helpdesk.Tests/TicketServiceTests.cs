using Helpdesk.Application.Common;
using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace Helpdesk.Tests;

public sealed class TicketServiceTests
{
    [Fact]
    public async Task Create_trims_fields_and_uses_authenticated_subject()
    {
        var repository = new FakeTicketRepository();
        var service = new TicketService(repository, new FakeCurrentUser("test-subject"), NullLogger<TicketService>.Instance);

        var result = await service.CreateAsync(new CreateTicketRequest
        {
            Title = "  Network issue  ",
            Description = "  A detailed report  ",
            Priority = TicketPriority.High
        }, CancellationToken.None);

        Assert.Equal("Network issue", result.Title);
        Assert.Equal("A detailed report", result.Description);
        Assert.Equal("test-subject", result.CreatedBy);
        Assert.Equal(TicketStatus.Open, result.Status);
    }

    [Fact]
    public async Task Create_rejects_whitespace_only_required_fields()
    {
        var service = new TicketService(new FakeTicketRepository(), new FakeCurrentUser("test-subject"), NullLogger<TicketService>.Instance);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => service.CreateAsync(new CreateTicketRequest
        {
            Title = "     ",
            Description = "       ",
            Priority = TicketPriority.Low
        }, CancellationToken.None));

        Assert.Contains("title", exception.Errors.Keys);
        Assert.Contains("description", exception.Errors.Keys);
    }

    private sealed class FakeCurrentUser(string subject) : ICurrentUser
    {
        public string Subject { get; } = subject;
        public string? Email => $"{Subject}@example.test";
        public string? DisplayName => Subject;
    }

    private sealed class FakeTicketRepository : ITicketRepository
    {
        public Ticket? Ticket { get; private set; }
        private readonly Dictionary<string, User> users = new(StringComparer.Ordinal);

        public Task<User> GetOrCreateUserAsync(
            string subject, string? email, string? displayName, CancellationToken cancellationToken)
        {
            if (!users.TryGetValue(subject, out var user))
            {
                user = new User(Guid.NewGuid(), subject, email, displayName);
                users.Add(subject, user);
            }
            return Task.FromResult(user);
        }

        public Task<(IReadOnlyList<TicketListItem> Items, int TotalCount)> ListAsync(
            TicketStatus? status, TicketPriority? priority, string? query, int page, int pageSize, CancellationToken cancellationToken) =>
            Task.FromResult(((IReadOnlyList<TicketListItem>)Array.Empty<TicketListItem>(), 0));

        public Task<Ticket?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Ticket?.Id == id ? Ticket : null);

        public Task AddAsync(Ticket ticket, CancellationToken cancellationToken)
        {
            Ticket = ticket;
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(
            Guid id, string title, string description, TicketPriority priority, DateTimeOffset updatedAt, CancellationToken cancellationToken) =>
            Task.FromResult(Ticket?.Id == id);

        public Task<TicketStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Ticket?.Id == id ? (TicketStatus?)Ticket.Status : null);

        public Task<bool> TryChangeStatusAsync(Guid id, TicketStatus expected, TicketStatus next, DateTimeOffset updatedAt, CancellationToken cancellationToken)
        {
            if (Ticket?.Id != id || Ticket.Status != expected)
                return Task.FromResult(false);
            Ticket.Update(Ticket.Title, Ticket.Description, Ticket.Priority, updatedAt);
            return Task.FromResult(true);
        }

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Ticket?.Id == id);

        public Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken) =>
            Task.FromResult((IReadOnlyList<Comment>)Array.Empty<Comment>());

        public Task AddCommentAsync(Comment comment, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
