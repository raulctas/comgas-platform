using System.Text.Json;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;

namespace Comgas.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Para los IIdempotentCommand (CON-06): si la clave ya se procesó, devuelve el resultado guardado sin volver a
/// ejecutar el caso de uso. La misma clave con otro tipo de command es un error (IdempotencyKeyReused).
/// </summary>
public sealed class IdempotencyBehavior(IIdempotencyStore store, IDateTimeProvider clock) : IPipelineBehavior
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<object?> Handle(object request, Func<Task<object?>> nextStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(nextStep);

        if (request is not IIdempotentCommand idempotentCommand)
        {
            return await nextStep();
        }

        var requestType = request.GetType().FullName!;
        var previous = await store.Find(idempotentCommand.IdempotencyKey, cancellationToken);
        if (previous is not null)
        {
            if (previous.RequestType != requestType)
            {
                throw new ComgasException(
                    ComgasErrorType.IdempotencyKeyReused,
                    "The idempotency key was already used by another request.");
            }

            var resultType = GetResultType(request.GetType());
            return previous.ResultJson is null || resultType is null
                ? null
                : JsonSerializer.Deserialize(previous.ResultJson, resultType, SerializerOptions);
        }

        var result = await nextStep();
        var resultJson = result is null ? null : JsonSerializer.Serialize(result, result.GetType(), SerializerOptions);
        await store.Save(
            new IdempotencyRecord(idempotentCommand.IdempotencyKey, requestType, resultJson, clock.UtcNow),
            cancellationToken);
        return result;
    }

    private static Type? GetResultType(Type requestType) =>
        requestType.GetInterfaces()
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>))
            .Select(type => type.GetGenericArguments()[0])
            .FirstOrDefault();
}
