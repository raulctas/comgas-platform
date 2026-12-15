using Microsoft.AspNetCore.Http;

namespace Comgas.BuildingBlocks.Host.Errors;

/// <summary>
/// Valor de "code" en Problem Details. La web traduce el error por este código; los errores de negocio llevan el suyo
/// (por ejemplo, CylinderLimitExceeded).
/// </summary>
public static class ProblemCodes
{
    public const string ValidationFailed = nameof(ValidationFailed);
    public const string BadRequest = nameof(BadRequest);
    public const string AntiforgeryTokenInvalid = nameof(AntiforgeryTokenInvalid);
    public const string Unauthenticated = nameof(Unauthenticated);
    public const string Forbidden = nameof(Forbidden);
    public const string NotFound = nameof(NotFound);
    public const string MethodNotAllowed = nameof(MethodNotAllowed);
    public const string Conflict = nameof(Conflict);
    public const string ConcurrentUpdate = nameof(ConcurrentUpdate);
    public const string Duplicated = nameof(Duplicated);
    public const string TooManyRequests = nameof(TooManyRequests);
    public const string InternalError = nameof(InternalError);
    public const string Error = nameof(Error);

    /// <summary>El código de un error que no lleva uno propio, según su estado HTTP.</summary>
    public static string ForStatus(int statusCode) =>
        statusCode switch
        {
            StatusCodes.Status400BadRequest => BadRequest,
            StatusCodes.Status401Unauthorized => Unauthenticated,
            StatusCodes.Status403Forbidden => Forbidden,
            StatusCodes.Status404NotFound => NotFound,
            StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
            StatusCodes.Status409Conflict => Conflict,
            StatusCodes.Status429TooManyRequests => TooManyRequests,
            StatusCodes.Status500InternalServerError => InternalError,
            _ => Error,
        };
}
