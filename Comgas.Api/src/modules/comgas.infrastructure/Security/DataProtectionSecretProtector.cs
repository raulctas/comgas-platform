using Comgas.Application.Business.Security;
using Microsoft.AspNetCore.DataProtection;

namespace Comgas.Infrastructure.Security;

/// <summary>Data Protection con un propósito propio; las claves se comparten entre la API y el worker (DataProtection:KeysPath).</summary>
public sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("Comgas.Secrets.v1");

    public string Protect(string secret) => _protector.Protect(secret);

    public string Unprotect(string protectedSecret) => _protector.Unprotect(protectedSecret);
}
