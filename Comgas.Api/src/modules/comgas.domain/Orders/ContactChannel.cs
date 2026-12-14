namespace Comgas.Domain.Orders;

/// <summary>Canal del contacto con quien no recoge.</summary>
public enum ContactChannel : byte
{
    Phone = 1,
    Email = 2,
    WhatsApp = 3,
}
