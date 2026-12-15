using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.Domain;

/// <summary>Códigos de error de negocio de Comgas (DOM-14). La API los devuelve como code en Problem Details.</summary>
public static class ComgasErrors
{
    public static readonly ComgasErrorType OutboxEmailNotFailed = new(nameof(OutboxEmailNotFailed));
    public static readonly ComgasErrorType ProductInvalidPrice = new(nameof(ProductInvalidPrice));
    public static readonly ComgasErrorType MunicipalityNotActive = new(nameof(MunicipalityNotActive));
    public static readonly ComgasErrorType PickupPointWithoutOpeningHours = new(nameof(PickupPointWithoutOpeningHours));
    public static readonly ComgasErrorType PickupPointInvalidOpeningHours = new(nameof(PickupPointInvalidOpeningHours));
}
