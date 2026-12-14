namespace Comgas.Domain.Orders;

/// <summary>Resultado del contacto con quien no recoge.</summary>
public enum ContactResult : byte
{
    Reached = 1,
    NoAnswer = 2,
    WrongNumber = 3,
    WillCollect = 4,
}
