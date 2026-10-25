using System.Net;

namespace Eider_Rider.Core.Common.Exceptions;

public class ExceptionBase : Exception
{
    public HttpStatusCode StatusCode { get; }

    protected ExceptionBase(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError) :
        base(message)
    {
        StatusCode = statusCode;
    }
}