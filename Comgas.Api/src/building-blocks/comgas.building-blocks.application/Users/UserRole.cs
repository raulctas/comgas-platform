namespace Comgas.BuildingBlocks.Application.Users;

/// <summary>Los roles de la plataforma.</summary>
public enum UserRole
{
    /// <summary>Pagador con cuenta opcional.</summary>
    Customer,

    /// <summary>Gestor de uno o varios puntos de entrega.</summary>
    Manager,

    /// <summary>Administrador: precios, puntos, gestores y procesos.</summary>
    Administrator,

    /// <summary>Directora administrativa: cupos y ventas por punto, y los pedidos solo para consultarlos.</summary>
    AdministrativeDirector,
}
