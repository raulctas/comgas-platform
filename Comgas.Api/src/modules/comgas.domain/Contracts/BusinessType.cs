namespace Comgas.Domain.Contracts;

/// <summary>Tipo de negocio de un contrato de negocio (SelfEmployed: trabajador por cuenta propia).</summary>
public enum BusinessType : byte
{
    Mipyme = 1,
    SelfEmployed = 2,
    Church = 3,
    Hostel = 4,
    Restaurant = 5,
    ForeignCompany = 6,
    Other = 7,
}
