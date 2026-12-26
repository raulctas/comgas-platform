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
        builder.ComplexProperty(product => product.Texts, texts =>
        {
            texts.Property(text => text.Name).HasColumnName("Product_Name").HasMaxLength(Product.NameMaxLength);
            texts.Property(text => text.NameEnglish).HasColumnName("Product_Name_English").HasMaxLength(Product.NameMaxLength);
            texts.Property(text => text.Description).HasColumnName("Description").HasMaxLength(Product.DescriptionMaxLength);
            texts.Property(text => text.DescriptionEnglish).HasColumnName("Description_English").HasMaxLength(Product.DescriptionMaxLength);
        });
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
        builder.HasMany(product => product.Changes).WithOne().HasForeignKey(change => change.ProductId);
        builder.Navigation(product => product.Changes).HasField("_changes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ProductChangeConfiguration : IEntityTypeConfiguration<ProductChange>
{
    public void Configure(EntityTypeBuilder<ProductChange> builder)
    {
        builder.Property(change => change.Id).ValueGeneratedNever();
        builder.Property(change => change.PriceFromAmount).HasColumnName("Price_From_Amount").HasPrecision(18, 2);
        builder.Property(change => change.PriceToAmount).HasColumnName("Price_To_Amount").HasPrecision(18, 2);
        builder.Property(change => change.CurrencyId).HasColumnName("ID_Currency").HasMaxLength(3).IsFixedLength();
        builder.HasIndex(change => change.CreatedAt);
    }
}
