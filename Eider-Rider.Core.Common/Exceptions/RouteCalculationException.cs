using System.Net;

namespace Eider_Rider.Core.Common.Exceptions;

public class RouteCalculationException(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError) 
    : ExceptionBase(message, statusCode);