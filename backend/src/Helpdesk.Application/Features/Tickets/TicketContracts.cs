using System.ComponentModel.DataAnnotations;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Features.Tickets;

public sealed class CreateTicketRequest
{
    [Required, TrimmedLength(5, 120)]
    public string Title { get; init; } = "";

    [Required, TrimmedLength(10, 2000)]
    public string Description { get; init; } = "";

    [Required]
    public TicketPriority? Priority { get; init; }
}

public sealed class UpdateTicketRequest
{
    [Required, TrimmedLength(5, 120)]
    public string Title { get; init; } = "";

    [Required, TrimmedLength(10, 2000)]
    public string Description { get; init; } = "";

    [Required]
    public TicketPriority? Priority { get; init; }
}

public sealed class ChangeTicketStatusRequest
{
    [Required]
    public TicketStatus? Status { get; init; }
}

public sealed class CreateCommentRequest
{
    [Required, TrimmedLength(2, 1000)]
    public string Text { get; init; } = "";
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class TrimmedLengthAttribute(int minimum, int maximum) : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string text)
            return true;

        var length = text.Trim().Length;
        return length >= minimum && length <= maximum;
    }

    public override string FormatErrorMessage(string name) =>
        $"{name} debe tener entre {minimum} y {maximum} caracteres después de quitar espacios al inicio y al final.";
}

public sealed record TicketListItem(
    Guid Id,
    string Title,
    TicketPriority Priority,
    TicketStatus Status,
    DateTimeOffset CreatedAt);

public sealed record TicketDetails(
    Guid Id,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string CreatedBy);

public sealed record CommentResponse(
    Guid Id,
    Guid TicketId,
    string Text,
    DateTimeOffset CreatedAt,
    string CreatedBy);

public sealed record TicketPage(
    IReadOnlyList<TicketListItem> Items,
    int Page,
    int PageSize,
    int TotalCount);
