using Helpdesk.Application.Features.Tickets;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    /// <summary>Lista tickets con filtros, búsqueda por prefijo y paginación.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TicketPage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TicketPage>> List(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        Ok(await tickets.ListAsync(status, priority, q, page, pageSize, cancellationToken));

    /// <summary>Devuelve el detalle de un ticket.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(TicketDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TicketDetails>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await tickets.GetAsync(id, cancellationToken));

    /// <summary>Crea un ticket abierto para el usuario autenticado.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(TicketDetails), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TicketDetails>> Create(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var created = await tickets.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Actualiza título, descripción y prioridad sin cambiar estado ni autoría.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(TicketDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TicketDetails>> Update(Guid id, UpdateTicketRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.UpdateAsync(id, request, cancellationToken));

    /// <summary>Avanza el ticket al siguiente estado permitido.</summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(TicketDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TicketDetails>> ChangeStatus(Guid id, ChangeTicketStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await tickets.ChangeStatusAsync(id, request.Status, cancellationToken));

    /// <summary>Lista comentarios en orden cronológico.</summary>
    [HttpGet("{id}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CommentResponse>>> GetComments(Guid id, CancellationToken cancellationToken) =>
        Ok(await tickets.GetCommentsAsync(id, cancellationToken));

    /// <summary>Agrega un comentario al ticket.</summary>
    [HttpPost("{id}/comments")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CommentResponse>> AddComment(Guid id, CreateCommentRequest request, CancellationToken cancellationToken)
    {
        var created = await tickets.AddCommentAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
