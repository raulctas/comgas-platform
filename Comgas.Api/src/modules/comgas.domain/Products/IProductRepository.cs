using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Products;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> FindBySlug(string slug, CancellationToken cancellationToken);

    /// <summary>Si algún producto tiene o tuvo ese slug: el de uno eliminado no se usa otra vez.</summary>
    Task<bool> HasExisted(string slug, CancellationToken cancellationToken);

    /// <summary>El orden de un producto nuevo: detrás de todos.</summary>
    Task<int> NextSortOrder(CancellationToken cancellationToken);
}
