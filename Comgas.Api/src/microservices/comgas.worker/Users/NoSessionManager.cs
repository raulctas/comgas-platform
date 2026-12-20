using Comgas.Application.Business.Accounts;
using Comgas.Domain.Users;

namespace Comgas.Worker.Users;

/// <summary>
/// El worker registra todos los casos de uso, pero no atiende peticiones: no abre ni cierra sesiones con cookie, que
/// son cosa de la API.
/// </summary>
internal sealed class NoSessionManager : ISessionManager
{
    public Task SignIn(User user, bool setupOnly, CancellationToken cancellationToken) => throw NotAvailable();

    public Task SignOut(CancellationToken cancellationToken) => throw NotAvailable();

    public Task RevokeAll(Guid userId, CancellationToken cancellationToken) => throw NotAvailable();

    private static InvalidOperationException NotAvailable() => new("Sessions are handled by the API, not by the worker.");
}
