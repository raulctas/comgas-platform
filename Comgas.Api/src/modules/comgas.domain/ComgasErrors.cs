using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.Domain;

/// <summary>Códigos de error de negocio de Comgas (DOM-14). La API los devuelve como code en Problem Details.</summary>
public static class ComgasErrors
{
    public static readonly ComgasErrorType EmailNotFailed = new(nameof(EmailNotFailed));
    public static readonly ComgasErrorType ProductInvalidPrice = new(nameof(ProductInvalidPrice));
    public static readonly ComgasErrorType MunicipalityNotActive = new(nameof(MunicipalityNotActive));
    public static readonly ComgasErrorType InvalidOpeningHours = new(nameof(InvalidOpeningHours));
    public static readonly ComgasErrorType ContractNotFound = new(nameof(ContractNotFound));
    public static readonly ComgasErrorType ContractNotActive = new(nameof(ContractNotActive));
    public static readonly ComgasErrorType ContractInvalidStatusTransition = new(nameof(ContractInvalidStatusTransition));
    public static readonly ComgasErrorType ContractBusinessDataRequired = new(nameof(ContractBusinessDataRequired));
    public static readonly ComgasErrorType TermsNotAccepted = new(nameof(TermsNotAccepted));
    public static readonly ComgasErrorType InvalidNationalId = new(nameof(InvalidNationalId));
    public static readonly ComgasErrorType InvalidPhoneNumber = new(nameof(InvalidPhoneNumber));
}
