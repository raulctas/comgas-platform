namespace Comgas.Application.Business.Security;

/// <summary>
/// Cifra secretos que hay que poder leer después (el secreto del doble factor; con el pago, el QR y el token del enlace
/// de seguimiento), con Data Protection.
/// </summary>
public interface ISecretProtector
{
    string Protect(string secret);

    string Unprotect(string protectedSecret);
}
