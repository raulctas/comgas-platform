using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;

namespace Comgas.Domain.Products;

/// <summary>Lo que se vende: cilindro nuevo con gas, recarga o módulo de instalación.</summary>
public sealed class Product : AggregateRoot
{
    public const int SlugMaxLength = 60;
    public const int NameMaxLength = 120;

    /// <summary>Para EF Core.</summary>
    private Product()
    {
        Slug = string.Empty;
        Name = string.Empty;
        Price = Money.Dollars(0);
    }

    private Product(string slug, string name, ProductType type, decimal? weightKilograms, Money price, int sortOrder)
    {
        Slug = slug;
        Name = name;
        Type = type;
        WeightKilograms = weightKilograms;
        Price = price;
        SortOrder = sortOrder;
        IsActive = true;
    }

    public string Slug { get; private set; }

    public string Name { get; private set; }

    public ProductType Type { get; private set; }

    /// <summary>Kilos de GLP; null en los módulos de instalación.</summary>
    public decimal? WeightKilograms { get; private set; }

    public Money Price { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>El pedido entrega un cilindro nuevo al titular.</summary>
    public bool IncludesCylinder => Type == ProductType.NewCylinderWithGas;

    /// <summary>El titular tiene que entregar un cilindro vacío a cambio.</summary>
    public bool RequiresReturnedCylinder => Type == ProductType.Refill;

    public static Product Create(string slug, string name, ProductType type, decimal? weightKilograms, Money price, int sortOrder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        CheckPrice(price);
        return new Product(slug, name, type, weightKilograms, price, sortOrder);
    }

    public void UpdatePrice(Money price)
    {
        CheckPrice(price);
        Price = price;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static void CheckPrice(Money price)
    {
        ArgumentNullException.ThrowIfNull(price);
        if (price.Amount <= 0)
        {
            throw new ComgasException(ComgasErrors.ProductInvalidPrice, "The price must be positive.");
        }
    }
}
