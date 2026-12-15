using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Products;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> FindBySlug(string slug, CancellationToken cancellationToken);
}
