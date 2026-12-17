using System.ComponentModel.DataAnnotations;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Features.Tickets;

public sealed class TicketService(ITicketRepository repository, ICurrentUser currentUser, ILogger<TicketService> logger)
{
    public async Task<TicketPage> ListAsync(
        string? status,
        string? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var parsedStatus = ParseEnum<TicketStatus>(status, "status", errors);
        var parsedPriority = ParseEnum<TicketPriority>(priority, "priority", errors);
        var normalizedQuery = query?.Trim();

        if (page < 1 || (pageSize is >= 1 and <= 100 && (long)(page - 1) * pageSize > int.MaxValue))
            errors["page"] = ["La página debe ser mayor que cero."];
        if (pageSize is < 1 or > 100)
            errors["pageSize"] = ["El tamaño de página debe estar entre 1 y 100."];
        if (normalizedQuery?.Length > 200)
            errors["q"] = ["La búsqueda admite hasta 200 caracteres."];
        ThrowIfInvalid(errors);

        var (items, totalCount) = await repository.ListAsync(
            parsedStatus, parsedPriority, string.IsNullOrEmpty(normalizedQuery) ? null : normalizedQuery,
            page, pageSize, cancellationToken);
        return new TicketPage(items, page, pageSize, totalCount);
    }

    public async Task<TicketDetails> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ToDetails(await FindAsync(id, cancellationToken));

    public async Task<TicketDetails> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        var now = UtcNow();
        var creator = await repository.GetOrCreateUserAsync(
            currentUser.Subject, currentUser.Email, currentUser.DisplayName, cancellationToken);
        var ticket = new Ticket(
            Guid.NewGuid(),
            request.Title.Trim(),
            request.Description.Trim(),
            request.Priority!.Value,
            now,
            creator);
        await repository.AddAsync(ticket, cancellationToken);
        logger.LogInformation("Ticket {TicketId} created", ticket.Id);
        return ToDetails(ticket);
    }

    public async Task<TicketDetails> UpdateAsync(Guid id, UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        if (!await repository.UpdateAsync(
                id, request.Title.Trim(), request.Description.Trim(), request.Priority!.Value, UtcNow(), cancellationToken))
            throw new ResourceNotFoundException("No se encontró el ticket.");
        logger.LogInformation("Ticket {TicketId} updated", id);
        return ToDetails(await FindAsync(id, cancellationToken));
    }

    public async Task<TicketDetails> ChangeStatusAsync(Guid id, TicketStatus? requestedStatus, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (requestedStatus is null || !Enum.IsDefined(requestedStatus.Value))
            errors["status"] = ["El estado es obligatorio y debe ser válido."];
        ThrowIfInvalid(errors);

        var current = await repository.GetStatusAsync(id, cancellationToken);
        if (current is null)
            throw new ResourceNotFoundException("No se encontró el ticket.");

        if (!TicketStatusRules.TryGetNext(current.Value, out var next))
            throw new RequestConflictException("El ticket ya está cerrado.");
        if (next != requestedStatus)
            throw new RequestConflictException($"Transición no permitida: {current} → {requestedStatus}.");
        if (!await repository.TryChangeStatusAsync(id, current.Value, next, UtcNow(), cancellationToken))
        {
            if (!await repository.ExistsAsync(id, cancellationToken))
                throw new ResourceNotFoundException("No se encontró el ticket.");
            throw new RequestConflictException("El estado del ticket cambió durante la solicitud. Recarga el detalle.");
        }

        logger.LogInformation("Ticket {TicketId} status changed from {PreviousStatus} to {NewStatus}", id, current.Value, next);
        return ToDetails(await FindAsync(id, cancellationToken));
    }

    public async Task<IReadOnlyList<CommentResponse>> GetCommentsAsync(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!await repository.ExistsAsync(ticketId, cancellationToken))
            throw new ResourceNotFoundException("No se encontró el ticket.");

        var comments = await repository.GetCommentsAsync(ticketId, cancellationToken);
        return comments.Select(ToComment).ToArray();
    }

    public async Task<CommentResponse> AddCommentAsync(Guid ticketId, CreateCommentRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        if (!await repository.ExistsAsync(ticketId, cancellationToken))
            throw new ResourceNotFoundException("No se encontró el ticket.");

        var creator = await repository.GetOrCreateUserAsync(
            currentUser.Subject, currentUser.Email, currentUser.DisplayName, cancellationToken);
        var comment = new Comment(Guid.NewGuid(), ticketId, request.Text.Trim(), UtcNow(), creator);
        await repository.AddCommentAsync(comment, cancellationToken);
        logger.LogInformation("Comment {CommentId} created for ticket {TicketId}", comment.Id, ticketId);
        return ToComment(comment);
    }

    private async Task<Ticket> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken)
        ?? throw new ResourceNotFoundException("No se encontró el ticket.");

    private static void Validate(object request)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
            return;

        var errors = results
            .SelectMany(result => (result.MemberNames.DefaultIfEmpty("request"))
                .Select(name => (Name: char.ToLowerInvariant(name[0]) + name[1..], Message: result.ErrorMessage ?? "Valor inválido.")))
            .GroupBy(error => error.Name)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray());
        ThrowIfInvalid(errors);
    }

    private static TEnum? ParseEnum<TEnum>(string? input, string key, IDictionary<string, string[]> errors)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var value = input.Trim();
        if (Enum.GetNames<TEnum>().FirstOrDefault(name => string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) is { } name)
            return Enum.Parse<TEnum>(name);

        errors[key] = ["El valor no es válido."];
        return null;
    }

    private static void ThrowIfInvalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0)
            throw new RequestValidationException(errors);
    }

    private static DateTimeOffset UtcNow()
    {
        var utc = DateTimeOffset.UtcNow;
        return new DateTimeOffset(utc.UtcDateTime.Ticks / TimeSpan.TicksPerMillisecond * TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
    }

    private static TicketDetails ToDetails(Ticket ticket) => new(
        ticket.Id, ticket.Title, ticket.Description, ticket.Priority, ticket.Status,
        ticket.CreatedAt, ticket.UpdatedAt, ticket.Creator.Subject);

    private static CommentResponse ToComment(Comment comment) => new(
        comment.Id, comment.TicketId, comment.Text, comment.CreatedAt, comment.Creator.Subject);
}
