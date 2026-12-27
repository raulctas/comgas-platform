namespace Comgas.BuildingBlocks.Host.Security;

/// <summary>
/// Políticas de los endpoints. Cada acción declara la suya con [Authorize(Policy = ...)] o es anónima con
/// [AllowAnonymous]; lo que no declara nada exige sesión (política por defecto).
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Pagador con cuenta opcional.</summary>
    public const string Customer = nameof(Customer);

    /// <summary>Panel de gestión: gestores y administradores.</summary>
    public const string Management = nameof(Management);

    /// <summary>Consultar los pedidos, los clientes y sus contratos: gestores, administradores y la dirección.</summary>
    public const string OrderReading = nameof(OrderReading);

    /// <summary>Cupos y ventas: la dirección y los administradores.</summary>
    public const string Direction = nameof(Direction);

    /// <summary>Administración: solo administradores.</summary>
    public const string Administration = nameof(Administration);
}
