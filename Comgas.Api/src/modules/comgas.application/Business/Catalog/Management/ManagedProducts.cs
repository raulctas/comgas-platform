using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Common;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Catalog.Management;

/// <summary>GET ~/management/products: todos los productos, también los que no se venden, por orden.</summary>
public sealed record GetManagedProductsQuery : Query<IReadOnlyList<ManagedProductDto>>;

/// <summary>GET ~/management/products/changes: los últimos cambios de todos los productos, del más reciente al más antiguo.</summary>
public sealed record GetProductChangesQuery : Query<IReadOnlyList<ProductChangeDto>>
{
    public const int MaxChanges = 50;
}

public sealed record ManagedProductDto(
    Guid ProductId,
    string Slug,
    LocalizedTextDto Name,
    LocalizedTextDto Description,
    ProductType Type,
    MoneyDto Price,
    bool IsActive,
    int RowVersion)
{
    internal static ManagedProductDto From(Product product) => new(
        product.Id,
        product.Slug,
        new LocalizedTextDto(product.Texts.Name, product.Texts.NameEnglish),
        new LocalizedTextDto(product.Texts.Description, product.Texts.DescriptionEnglish),
        product.Type,
        new MoneyDto(product.Price.Amount, product.Price.CurrencyId),
        product.IsActive,
        product.RowVersion);
}

/// <summary>Cambia el precio (PriceFrom y PriceTo) o si se vende (IsActiveTo). AuthorName: null si no lo hizo una persona.</summary>
public sealed record ProductChangeDto(
    Guid ProductChangeId,
    LocalizedTextDto ProductName,
    DateTime ChangedAt,
    string? AuthorName,
    MoneyDto? PriceFrom,
    MoneyDto? PriceTo,
    bool? IsActiveTo);

/// <summary>
/// PUT ~/management/products/{productId}: precio y si se vende. Los pedidos ya hechos guardan su precio. RowVersion es la
/// del listado: si alguien lo cambió después, 409 (ConcurrentUpdate).
/// </summary>
public sealed record UpdateProductCommand : Command<ManagedProductDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid ProductId { get; init; }

    /// <summary>En la divisa que ya tiene el producto.</summary>
    [Required]
    [Range(0.01, 10_000)]
    public decimal? Price { get; init; }

    [Required]
    public bool? IsActive { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class GetManagedProductsQueryHandler(ICatalogReadRepository catalog) : QueryHandler<GetManagedProductsQuery, IReadOnlyList<ManagedProductDto>>
{
    public override Task<IReadOnlyList<ManagedProductDto>> Handle(GetManagedProductsQuery query, CancellationToken cancellationToken) =>
        catalog.GetManagedProducts(cancellationToken);
}

public sealed class GetProductChangesQueryHandler(ICatalogReadRepository catalog) : QueryHandler<GetProductChangesQuery, IReadOnlyList<ProductChangeDto>>
{
    public override Task<IReadOnlyList<ProductChangeDto>> Handle(GetProductChangesQuery query, CancellationToken cancellationToken) =>
        catalog.GetProductChanges(GetProductChangesQuery.MaxChanges, cancellationToken);
}

public sealed class UpdateProductCommandHandler(IUnitOfWork unitOfWork, IProductRepository products)
    : CommandHandler<UpdateProductCommand, ManagedProductDto>(unitOfWork)
{
    public override async Task<ManagedProductDto> Handle(UpdateProductCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var product = await products.GetById(command.ProductId, cancellationToken);
        if (product.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(Product), product.Slug);
        }

        product.UpdatePrice(new Money(command.Price!.Value, product.Price.CurrencyId));
        if (command.IsActive!.Value)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        return ManagedProductDto.From(product);
    }
}
