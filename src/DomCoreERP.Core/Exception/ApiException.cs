namespace DomCoreERP.Core.Exception;

public class ApiException : System.Exception
{
    public int StatusCode { get; }
    public ApiException(string message, int statusCode) : base(message) => StatusCode = statusCode;
}

public class UnauthorizedException : ApiException
{
    public UnauthorizedException(string message = "Unauthorized.") : base(message, 401) { }
}

public class ForbiddenException : ApiException
{
    public ForbiddenException(string message = "Forbidden.") : base(message, 403) { }
}

public class NotFoundException : ApiException
{
    public NotFoundException(string message = "Not found.") : base(message, 404) { }
}

public class ConflictException : ApiException
{
    public ConflictException(string message) : base(message, 409) { }
}