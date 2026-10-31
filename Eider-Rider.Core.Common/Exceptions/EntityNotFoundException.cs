using System.Net;

namespace Eider_Rider.Core.Common.Exceptions;

public class EntityNotFoundException(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
    : ExceptionBase(message, statusCode); 