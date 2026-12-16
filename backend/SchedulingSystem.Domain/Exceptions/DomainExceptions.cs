namespace SchedulingSystem.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message);

public sealed class NotFoundException(string message) : DomainException(message);

public sealed class DomainValidationException(string message) : DomainException(message);

public sealed class ConflictException(string message) : DomainException(message);

public sealed class AuthenticationFailedException(string message) : DomainException(message);

public sealed class ForbiddenAccessException(string message) : DomainException(message);
