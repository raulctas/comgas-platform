using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contracts;

namespace Comgas.Domain.Contacts;

/// <summary>
/// Una persona en Cuba que puede recoger los pedidos de un cliente. El pedido copia sus datos al comprar: corregirla o
/// borrarla después no cambia los pedidos ya hechos.
/// </summary>
public sealed class Contact : AggregateRoot
{
    public const int FullNameMinLength = 2;
    public const int FullNameMaxLength = 120;

    /// <summary>Para EF Core.</summary>
    private Contact()
    {
        FullName = string.Empty;
        NationalId = null!;
        Phone = null!;
    }

    public Contact(Guid ownerUserId, string fullName, NationalId nationalId, PhoneNumber phone)
        : this()
    {
        OwnerUserId = ownerUserId;
        Update(fullName, nationalId, phone);
    }

    /// <summary>La cuenta del cliente.</summary>
    public Guid OwnerUserId { get; private set; }

    public string FullName { get; private set; }

    /// <summary>El carné que se comprueba en la entrega. No se repite entre los contactos de un cliente.</summary>
    public NationalId NationalId { get; private set; }

    public PhoneNumber Phone { get; private set; }

    public void Update(string fullName, NationalId nationalId, PhoneNumber phone)
    {
        ArgumentNullException.ThrowIfNull(nationalId);
        ArgumentNullException.ThrowIfNull(phone);
        var name = fullName?.Trim() ?? string.Empty;
        if (name.Length is < FullNameMinLength or > FullNameMaxLength)
        {
            throw new ArgumentException($"The name has {FullNameMinLength} to {FullNameMaxLength} characters.", nameof(fullName));
        }

        FullName = name;
        NationalId = nationalId;
        Phone = phone;
    }
}

public interface IContactRepository : IRepository<Contact>
{
    /// <summary>Los de una cuenta, por nombre.</summary>
    Task<IReadOnlyList<Contact>> GetByOwner(Guid userId, CancellationToken cancellationToken);
}
