namespace SupportDesk.Domain.Exceptions;

/// <summary>
/// Thrown when a business rule is violated (e.g. invalid conversation state transition).
/// Mapped to HTTP 409 Conflict by the API.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
