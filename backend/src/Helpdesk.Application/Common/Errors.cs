namespace Helpdesk.Application.Common;

public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("La solicitud contiene datos inválidos.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class ResourceNotFoundException(string message) : Exception(message) { }

public sealed class RequestConflictException(string message) : Exception(message) { }
