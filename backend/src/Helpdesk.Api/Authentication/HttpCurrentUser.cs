using System.Security.Claims;
using Helpdesk.Application.Common;

namespace Helpdesk.Api.Authentication;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Subject =>
        accessor.HttpContext?.User.FindFirstValue("sub")
        ?? throw new UnauthorizedAccessException("El token no contiene un subject válido.");

    public string? Email => accessor.HttpContext?.User.FindFirstValue("email");
    public string? DisplayName => accessor.HttpContext?.User.FindFirstValue("name");
}
