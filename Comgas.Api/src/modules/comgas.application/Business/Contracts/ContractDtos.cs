using Comgas.Application.Business.Catalog;
using Comgas.Domain.Contracts;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Contracts;

public sealed record ContractCreatedDto(string ContractNumber, string HolderMaskedName, string MunicipalityName, DateTime CreatedAt);

public sealed record PurchaseOptionDto(Guid ProductId, string Slug, ProductType Type, MoneyDto Price, int MaxItemsQuantity);

/// <summary>Lo que puede comprar un contrato, sin carné, teléfono, correo ni dirección.</summary>
public sealed record ContractPurchaseOptionsDto(
    string ContractNumber,
    CustomerSegment Segment,
    string HolderMaskedName,
    Guid MunicipalityId,
    string MunicipalityName,
    Guid ProvinceId,
    string ProvinceName,
    Guid? SuggestedPickupPointId,
    int HeldCylindersQuantity,
    IReadOnlyList<PurchaseOptionDto> Options,
    bool IsPaymentAvailable);

/// <summary>Sección Contracts: versión vigente de las condiciones de venta y privacidad que se aceptan al darse de alta.</summary>
public sealed class ContractOptions
{
    public const string SectionName = "Contracts";

    public string TermsVersion { get; set; } = "2026-12";
}

/// <summary>Sección Accounts: reglas de las cuentas que se pueden cambiar sin desplegar código.</summary>
public sealed class AccountOptions
{
    public const string SectionName = "Accounts";

    /// <summary>Exigir el doble factor a los administradores. Desactivado mientras se prueba la web.</summary>
    public bool AdministratorsRequireTwoFactor { get; set; }
}

/// <summary>Sección CommercialNotifications: direcciones de COMGAS SURL que reciben copia de contratos y compras.</summary>
public sealed class CommercialNotificationOptions
{
    public const string SectionName = "CommercialNotifications";

    public IList<string> CommercialAddresses { get; init; } = [];

    public IList<string> AccountingAddresses { get; init; } = [];
}
