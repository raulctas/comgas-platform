using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Comgas.BuildingBlocks.Host.Errors;

/// <param name="StatusCode">Estado HTTP.</param>
/// <param name="Code">Valor de "code".</param>
/// <param name="Detail">Texto para quien desarrolla; nunca con datos personales.</param>
/// <param name="Details">Datos del error de negocio (por ejemplo, el máximo permitido).</param>
public sealed record ProblemMapping(
    int StatusCode,
    string Code,
    string? Detail = null,
    IReadOnlyDictionary<string, object?>? Details = null);

/// <summary>Cómo se responde a cada excepción conocida (API-16). Lo que no se conoce es un 500 sin detalles.</summary>
public static class ExceptionProblemMapping
{
    public static ProblemMapping? For(Exception exception) =>
        exception switch
        {
            ConflictException conflict => new ProblemMapping(
                StatusCodes.Status409Conflict,
                conflict.ErrorType.Code,
                conflict.Message,
                conflict.Details.Count > 0 ? conflict.Details : null),
            ComgasException business => new ProblemMapping(
                StatusCodes.Status400BadRequest,
                business.ErrorType.Code,
                business.Message,
                business.Details.Count > 0 ? business.Details : null),
            NotFoundException notFound => new ProblemMapping(StatusCodes.Status404NotFound, notFound.ErrorType?.Code ?? ProblemCodes.NotFound),
            ForbiddenException => new ProblemMapping(StatusCodes.Status403Forbidden, ProblemCodes.Forbidden),
            UnauthenticatedException => new ProblemMapping(StatusCodes.Status401Unauthorized, ProblemCodes.Unauthenticated),
            ConcurrentUpdateException => new ProblemMapping(StatusCodes.Status409Conflict, ProblemCodes.ConcurrentUpdate),
            DuplicateEntryException => new ProblemMapping(StatusCodes.Status409Conflict, ProblemCodes.Duplicated),
            _ => null,
        };
}
