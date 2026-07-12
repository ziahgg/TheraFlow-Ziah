namespace TheraFlow.Shared.Exceptions;

/// <summary>
/// Base type for exceptions raised by module domain/application layers that the API's exception
/// middleware knows how to translate into an HTTP response, instead of a generic 500.
/// </summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>The request violates a business rule (e.g. overlapping appointment). Maps to 400.</summary>
public class ValidationFailedException(string message) : DomainException(message);

/// <summary>The requested entity does not exist. Maps to 404.</summary>
public class NotFoundException(string message) : DomainException(message);

/// <summary>The request conflicts with existing state (e.g. double-booking). Maps to 409.</summary>
public class ConflictException(string message) : DomainException(message);

/// <summary>The caller is authenticated but not allowed to act on this resource. Maps to 403.</summary>
public class ForbiddenException(string message) : DomainException(message);
