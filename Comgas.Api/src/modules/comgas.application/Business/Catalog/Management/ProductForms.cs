using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Common;
using Comgas.Domain.Cylinders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Catalog.Management;

/// <summary>Lo que se lee de un producto en la web, en los dos idiomas.</summary>
public abstract record ProductForm : Command<ManagedProductDto>
{
    [Required]
    [StringLength(Product.NameMaxLength, MinimumLength = 2)]
    public string? Name { get; init; }

    [Required]
    [StringLength(Product.NameMaxLength, MinimumLength = 2)]
    public string? NameEnglish { get; init; }

    [Required]
    [StringLength(Product.DescriptionMaxLength, MinimumLength = 5)]
    public string? Description { get; init; }

    [Required]
    [StringLength(Product.DescriptionMaxLength, MinimumLength = 5)]
    public string? DescriptionEnglish { get; init; }

    internal ProductTexts ToTexts() => new(Name!.Trim(), NameEnglish!.Trim(), Description!.Trim(), DescriptionEnglish!.Trim());
}

/// <summary>POST ~/management/products: un producto nuevo, a la venta y en todos los puntos de entrega.</summary>
public sealed record CreateProductCommand : ProductForm
{
    /// <summary>No se puede cambiar después: de él dependen los límites de compra y los cilindros que se entregan.</summary>
    [Required]
    [EnumDataType(typeof(ProductType))]
    public ProductType? Type { get; init; }

    /// <summary>En dólares.</summary>
    [Required]
    [Range(0.01, 10_000)]
    public decimal? Price { get; init; }
}

/// <summary>PUT ~/management/products/{productId}/texts. RowVersion es la del listado: si alguien lo cambió después, 409.</summary>
public sealed record UpdateProductTextsCommand : ProductForm
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid ProductId { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

/// <summary>DELETE ~/management/products/{productId}: borrado lógico; los pedidos y el registro de cambios lo conservan.</summary>
public sealed record DeleteProductCommand(Guid ProductId) : Command;

public sealed class CreateProductCommandHandler(IUnitOfWork unitOfWork, IProductRepository products, IPickupPointRepository points)
    : CommandHandler<CreateProductCommand, ManagedProductDto>(unitOfWork)
{
    public override async Task<ManagedProductDto> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var product = Product.Create(
            await FreeSlug(command.Name!, cancellationToken),
            command.ToTexts(),
            command.Type!.Value,
            command.Type == ProductType.InstallationModule ? null : Cylinder.NominalWeightKilograms,
            Money.Dollars(command.Price!.Value),
            await products.NextSortOrder(cancellationToken));
        products.Insert(product);
        foreach (var point in await points.GetAll(cancellationToken))
        {
            point.SetAvailableProducts([.. point.AvailableProductIds, product.Id]);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        return ManagedProductDto.From(product);
    }

    /// <summary>«Módulo de instalación» → modulo-de-instalacion; con un número detrás si ya se usó.</summary>
    private async Task<string> FreeSlug(string name, CancellationToken cancellationToken)
    {
        var words = new StringBuilder();
        foreach (var letter in name.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                words.Append(letter);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark && words.Length > 0 && words[^1] != '-')
            {
                words.Append('-');
            }
        }

        var text = words.ToString();
        text = text[..Math.Min(text.Length, Product.SlugMaxLength - 5)].Trim('-');
        var slug = text.Length > 0 ? text : "producto";
        var candidate = slug;
        for (var number = 2; await products.HasExisted(candidate, cancellationToken); number++)
        {
            candidate = $"{slug}-{number}";
        }

        return candidate;
    }
}

public sealed class UpdateProductTextsCommandHandler(IUnitOfWork unitOfWork, IProductRepository products)
    : CommandHandler<UpdateProductTextsCommand, ManagedProductDto>(unitOfWork)
{
    public override async Task<ManagedProductDto> Handle(UpdateProductTextsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var product = await products.GetById(command.ProductId, cancellationToken);
        if (product.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(Product), product.Slug);
        }

        product.UpdateTexts(command.ToTexts());
        await UnitOfWork.CommitAsync(cancellationToken);
        return ManagedProductDto.From(product);
    }
}

public sealed class DeleteProductCommandHandler(IUnitOfWork unitOfWork, IProductRepository products, IPickupPointRepository points)
    : CommandHandler<DeleteProductCommand>(unitOfWork)
{
    public override async Task Handle(DeleteProductCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var product = await products.GetById(command.ProductId, cancellationToken);
        product.Delete();
        foreach (var point in await points.GetAll(cancellationToken))
        {
            point.SetAvailableProducts([.. point.AvailableProductIds.Where(productId => productId != product.Id)]);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
