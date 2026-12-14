namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>Regla de negocio incumplida: la API responde 400 con su código.</summary>
public class ComgasException : Exception
{
    private static readonly IReadOnlyDictionary<string, object?> NoDetails = new Dictionary<string, object?>();

    public ComgasException(ComgasErrorType errorType, string message, IReadOnlyDictionary<string, object?>? details = null)
        : base(message)
    {
        ErrorType = errorType;
        Details = details ?? NoDetails;
    }

    public ComgasErrorType ErrorType { get; }

    public IReadOnlyDictionary<string, object?> Details { get; }
}
