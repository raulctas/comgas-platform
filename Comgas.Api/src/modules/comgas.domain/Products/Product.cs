using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;

namespace Comgas.Domain.Products;

/// <summary>Lo que se vende: cilindro nuevo con gas, recarga o módulo de instalación.</summary>
public sealed class Product : AggregateRoot, IHasRowVersion
{
    public const int SlugMaxLength = 60;
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;
    private readonly List<ProductChange> _changes = [];

    /// <summary>Para EF Core.</summary>
    private Product()
    {
        Slug = string.Empty;
        Texts = new ProductTexts(string.Empty, string.Empty, string.Empty, string.Empty);
        Price = Money.Dollars(0);
    }

    private Product(Guid id, string slug, ProductTexts texts, ProductType type, decimal? weightKilograms, Money price, int sortOrder)
        : base(id)
    {
        Slug = slug;
        Texts = texts;
        Type = type;
        WeightKilograms = weightKilograms;
        Price = price;
        SortOrder = sortOrder;
        IsActive = true;
    }

    public string Slug { get; private set; }

    /// <summary>Lo que se lee en la web, en sus dos idiomas.</summary>
    public ProductTexts Texts { get; private set; }

    public ProductType Type { get; private set; }

    /// <summary>Kilos de GLP; null en los módulos de instalación.</summary>
    public decimal? WeightKilograms { get; private set; }

    public Money Price { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Los cambios hechos con este objeto; el historial completo se lee con ICatalogReadRepository.</summary>
    public IReadOnlyList<ProductChange> Changes => _changes;

    public int RowVersion { get; private set; }

    /// <summary>El pedido entrega un cilindro nuevo al titular.</summary>
    public bool IncludesCylinder => Type == ProductType.NewCylinderWithGas;

    /// <summary>El titular tiene que entregar un cilindro vacío a cambio.</summary>
    public bool RequiresReturnedCylinder => Type == ProductType.Refill;

    /// <summary>Sin id, uno nuevo; los datos de arranque llevan el suyo fijo.</summary>
    public static Product Create(string slug, ProductTexts texts, ProductType type, decimal? weightKilograms, Money price, int sortOrder, Guid? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        CheckTexts(texts);
        CheckPrice(price);
        return new Product(id ?? Guid.CreateVersion7(), slug, texts, type, weightKilograms, price, sortOrder);
    }

    public void UpdatePrice(Money price)
    {
        CheckPrice(price);
        if (price == Price)
        {
            return;
        }

        _changes.Add(ProductChange.OfPrice(Id, Price, price));
        Price = price;
    }

    /// <summary>Los pedidos ya hechos conservan el nombre con el que se compró.</summary>
    public void UpdateTexts(ProductTexts texts)
    {
        CheckTexts(texts);
        Texts = texts;
    }

    public void Activate() => SetActive(true);

    /// <summary>Se deja de vender sin borrarlo: los pedidos ya hechos no cambian.</summary>
    public void Deactivate() => SetActive(false);

    /// <summary>Deja de venderse, y así queda en el registro de cambios.</summary>
    public override void Delete()
    {
        Deactivate();
        base.Delete();
    }

    private void SetActive(bool isActive)
    {
        if (isActive == IsActive)
        {
            return;
        }

        _changes.Add(ProductChange.OfAvailability(Id, isActive));
        IsActive = isActive;
    }

    private static void CheckTexts(ProductTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentException.ThrowIfNullOrWhiteSpace(texts.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(texts.NameEnglish);
    }

    private static void CheckPrice(Money price)
    {
        ArgumentNullException.ThrowIfNull(price);
        if (price.Amount <= 0)
        {
            throw new ComgasException(ComgasErrors.ProductInvalidPrice, "The price must be positive.");
        }
    }
}
