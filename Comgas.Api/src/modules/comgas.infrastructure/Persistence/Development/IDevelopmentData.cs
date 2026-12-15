namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Datos de desarrollo de una parte del modelo (productos, puntos de entrega, usuarios de prueba...), sacados de la
/// pestaña Datos iniciales de la definición. Se cargan en cada arranque, así que cada implementación solo añade lo que
/// falta. Se registran con <see cref="DevelopmentDatabaseServiceCollectionExtensions.AddDevelopmentData{TData}"/>.
/// </summary>
public interface IDevelopmentData
{
    Task LoadAsync(CancellationToken cancellationToken);
}
