using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Contracts;

namespace Comgas.Application.Business.Contracts;

/// <summary>El carné y el teléfono que se escriben en un formulario, con un error que la web sabe explicar.</summary>
internal static class ContractInput
{
    public static NationalId NationalIdFrom(string value)
    {
        try
        {
            return new NationalId(value);
        }
        catch (ArgumentException)
        {
            throw new ComgasException(ComgasErrors.InvalidNationalId, "A national id has exactly 11 digits.");
        }
    }

    public static PhoneNumber PhoneFrom(string value)
    {
        try
        {
            return new PhoneNumber(value);
        }
        catch (ArgumentException)
        {
            throw new ComgasException(ComgasErrors.InvalidPhoneNumber, "The phone number needs the country code (+53...).");
        }
    }
}
