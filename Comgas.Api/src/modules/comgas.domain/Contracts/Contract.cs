using System.Net.Mail;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Emails;

namespace Comgas.Domain.Contracts;

/// <summary>
/// Contrato de suministro de gas de un cliente: uno por cuenta, que se crea solo en su primera compra. Los cilindros son
/// del contrato; quién recoge cada pedido se elige entre los contactos del cliente. El carné, el teléfono y el domicilio
/// son opcionales, porque el cliente puede vivir fuera de Cuba.
/// </summary>
public sealed class Contract : AggregateRoot, IHasRowVersion
{
    public const int HolderFullNameMinLength = 2;
    public const int HolderFullNameMaxLength = 120;
    public const int BusinessNameMaxLength = 150;
    public const int TaxIdMaxLength = 20;
    public const int EmailMaxLength = 254;
    public const int AddressMaxLength = 250;
    public const int TermsVersionMaxLength = 20;

    private readonly List<ContractChange> _changes = [];

    /// <summary>Para EF Core.</summary>
    private Contract()
    {
        Number = null!;
        HolderFullName = string.Empty;
        Email = string.Empty;
        LanguageCode = EmailLanguage.Spanish;
        TermsVersion = string.Empty;
        TermsLanguageCode = EmailLanguage.Spanish;
    }

    private Contract(ContractNumber number, ContractDetails details, DateTime termsAcceptedAt, string termsVersion, Guid idempotencyKey)
    {
        Number = number;
        Status = ContractStatus.Active;
        TermsAcceptedAt = termsAcceptedAt;
        TermsVersion = termsVersion;
        TermsLanguageCode = EmailLanguage.Normalize(details.LanguageCode);
        IdempotencyKey = idempotencyKey;
        HolderFullName = string.Empty;
        Email = string.Empty;
        LanguageCode = EmailLanguage.Spanish;
        Apply(details);
    }

    public ContractNumber Number { get; private set; }

    public CustomerSegment Segment { get; private set; }

    /// <summary>Solo en negocios.</summary>
    public BusinessType? BusinessType { get; private set; }

    /// <summary>Solo en negocios.</summary>
    public string? BusinessName { get; private set; }

    /// <summary>NIT del negocio (provisional).</summary>
    public string? TaxId { get; private set; }

    /// <summary>El cliente, o la persona de contacto en un negocio.</summary>
    public string HolderFullName { get; private set; }

    public NationalId? NationalId { get; private set; }

    public PhoneNumber? Phone { get; private set; }

    public string Email { get; private set; }

    /// <summary>Domicilio de contacto; la entrega es siempre en un punto.</summary>
    public string? Address { get; private set; }

    public Guid? MunicipalityId { get; private set; }

    /// <summary>El último punto elegido al comprar; la compra lo propone.</summary>
    public Guid? PreferredPickupPointId { get; private set; }

    /// <summary>El último contacto que recogió; la compra lo propone.</summary>
    public Guid? PreferredContactId { get; private set; }

    public ContractStatus Status { get; private set; }

    /// <summary>Idioma de los correos al titular.</summary>
    public string LanguageCode { get; private set; }

    public DateTime TermsAcceptedAt { get; private set; }

    public string TermsVersion { get; private set; }

    /// <summary>Idioma en que se leyeron las condiciones.</summary>
    public string TermsLanguageCode { get; private set; }

    /// <summary>La clave de la compra con la que se creó.</summary>
    public Guid IdempotencyKey { get; private set; }

    public int RowVersion { get; private set; }

    /// <summary>La cuenta del cliente. Null en los de ejemplo.</summary>
    public Guid? OwnerUserId { get; private set; }

    /// <summary>Correcciones y cambios de estado hechos desde el panel. Al leer el contrato no se cargan.</summary>
    public IReadOnlyList<ContractChange> Changes => _changes;

    public bool CanBuy => Status == ContractStatus.Active;

    /// <summary>
    /// Alta: correo válido, nombre de 2 a 120 caracteres; un negocio necesita nombre y tipo; las condiciones tienen que
    /// estar aceptadas. Publica CreatedContractDomainEvent.
    /// </summary>
    public static Contract Create(ContractNumber number, ContractDetails details, bool acceptsTerms, string termsVersion, DateTime acceptedAt, Guid idempotencyKey)
    {
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(details);
        ArgumentException.ThrowIfNullOrWhiteSpace(termsVersion);
        if (!acceptsTerms)
        {
            throw new ComgasException(ComgasErrors.TermsNotAccepted, "The terms of sale and the privacy policy must be accepted.");
        }

        var contract = new Contract(number, details, acceptedAt, termsVersion, idempotencyKey);
        contract.AddDomainEvent(new CreatedContractDomainEvent(contract.Id, acceptedAt));
        return contract;
    }

    /// <summary>
    /// Liga el contrato a la cuenta de su cliente. Cada cuenta tiene uno.
    /// </summary>
    public void AssignTo(Guid userId) => OwnerUserId = userId;

    /// <summary>Guarda el punto y el contacto de la última compra, para proponerlos en la siguiente.</summary>
    public void Prefer(Guid pickupPointId, Guid? contactId)
    {
        PreferredPickupPointId = pickupPointId;
        PreferredContactId = contactId;
    }

    /// <summary>Suspender, reactivar o dar de baja. La baja es definitiva.</summary>
    public void ChangeStatus(ContractStatus status)
    {
        if (Status == ContractStatus.Terminated && status != ContractStatus.Terminated)
        {
            throw new ConflictException(ComgasErrors.ContractInvalidStatusTransition, "A terminated contract cannot change its status.");
        }

        Status = status;
    }

    /// <summary>Suspender o reactivar desde el panel: queda el motivo. Si ya está así, no cambia nada.</summary>
    public void ChangeStatus(ContractStatus status, string reason)
    {
        if (status == Status)
        {
            return;
        }

        ChangeStatus(status);
        _changes.Add(new ContractChange(Id, reason, status, null));
    }

    /// <summary>
    /// Corrige los datos desde el panel, con una nota. El tipo de contrato no cambia, y uno de baja no se corrige. Los
    /// pedidos ya hechos conservan los datos que tenían.
    /// </summary>
    public void Correct(ContractDetails details, string note)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (Status == ContractStatus.Terminated)
        {
            throw new ConflictException(ComgasErrors.ContractInvalidStatusTransition, "A terminated contract cannot be corrected.");
        }

        var before = Fields();
        Apply(details with { Segment = Segment });
        var changed = Fields().Zip(before).Where(pair => !Equals(pair.First.Value, pair.Second.Value)).Select(pair => pair.First.Name).ToList();
        if (changed.Count > 0)
        {
            _changes.Add(new ContractChange(Id, note, null, string.Join(',', changed)));
        }
    }

    /// <summary>Lanza ContractNotActive (409) si el contrato no puede comprar.</summary>
    public void EnsureCanBuy()
    {
        if (!CanBuy)
        {
            throw new ConflictException(ComgasErrors.ContractNotActive, "The contract is not active.");
        }
    }

    private (string Name, object? Value)[] Fields() =>
    [
        (nameof(HolderFullName), HolderFullName),
        (nameof(NationalId), NationalId?.Value),
        (nameof(Phone), Phone?.Value),
        (nameof(Email), Email),
        (nameof(MunicipalityId), MunicipalityId),
        (nameof(Address), Address),
        (nameof(BusinessType), BusinessType),
        (nameof(BusinessName), BusinessName),
        (nameof(TaxId), TaxId),
        (nameof(LanguageCode), LanguageCode),
    ];

    private void Apply(ContractDetails details)
    {
        var name = details.HolderFullName?.Trim() ?? string.Empty;
        if (name.Length is < HolderFullNameMinLength or > HolderFullNameMaxLength)
        {
            throw new ArgumentException($"The holder name has {HolderFullNameMinLength} to {HolderFullNameMaxLength} characters.", nameof(details));
        }

        var email = details.Email?.Trim() ?? string.Empty;
        if (email.Length > EmailMaxLength || !MailAddress.TryCreate(email, out _))
        {
            throw new ArgumentException("The email is not valid.", nameof(details));
        }

        var isBusiness = details.Segment == CustomerSegment.Business;
        if (isBusiness && (details.BusinessType is null || string.IsNullOrWhiteSpace(details.BusinessName)))
        {
            throw new ComgasException(ComgasErrors.ContractBusinessDataRequired, "A business contract needs the business name and type.");
        }

        Segment = details.Segment;
        BusinessType = isBusiness ? details.BusinessType : null;
        BusinessName = isBusiness ? details.BusinessName!.Trim() : null;
        TaxId = isBusiness && !string.IsNullOrWhiteSpace(details.TaxId) ? details.TaxId.Trim() : null;
        HolderFullName = name;
        NationalId = details.NationalId;
        Phone = details.Phone;
        Email = email;
        Address = string.IsNullOrWhiteSpace(details.Address) ? null : details.Address.Trim();
        MunicipalityId = details.MunicipalityId;
        LanguageCode = EmailLanguage.Normalize(details.LanguageCode);
    }
}

/// <summary>Los datos del cliente en su contrato: los de su cuenta al crearlo, y los que corrija el gestor.</summary>
public sealed record ContractDetails(
    CustomerSegment Segment,
    BusinessType? BusinessType,
    string? BusinessName,
    string? TaxId,
    string HolderFullName,
    NationalId? NationalId,
    PhoneNumber? Phone,
    string Email,
    Guid? MunicipalityId,
    string? Address,
    string? LanguageCode);
