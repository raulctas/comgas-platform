using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Catalog;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(product => product.Slug).HasMaxLength(Product.SlugMaxLength);
        builder.Property(product => product.Name).HasColumnName("Product_Name").HasMaxLength(Product.NameMaxLength);
        builder.HasEnumeration(product => product.Type);
        builder.Property(product => product.WeightKilograms).IsWeight();
        builder.ComplexProperty(product => product.Price, price =>
        {
            price.Property(money => money.Amount).HasColumnName("Price_Amount").IsAmount();
            price.Property(money => money.CurrencyId).HasColumnName("ID_Currency").IsCurrency();
        });
        builder.Ignore(product => product.IncludesCylinder);
        builder.Ignore(product => product.RequiresReturnedCylinder);
        builder.HasActiveUniqueIndex(product => product.Slug);
    }
}
