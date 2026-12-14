namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Código de error de negocio que la API devuelve en Problem Details (400 con code). Los módulos definen los suyos
/// como campos estáticos; aquí solo están los de las clases base.
/// </summary>
public readonly record struct ComgasErrorType(string Code)
{
    public static readonly ComgasErrorType EntityCannotBeDeleted = new(nameof(EntityCannotBeDeleted));

    public static readonly ComgasErrorType IdempotencyKeyReused = new(nameof(IdempotencyKeyReused));

    public override string ToString() => Code;
}
