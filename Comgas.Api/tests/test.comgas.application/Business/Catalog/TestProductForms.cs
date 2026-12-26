using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Moq;

namespace Comgas.Application.Tests.Business.Catalog;

[TestClass]
public sealed class TestCreateProductCommandHandler : CommandHandlerTesterBase<CreateProductCommandHandler>
{
    [TestMethod]
    [DataRow(" ¡Módulo  de Instalación! ", ProductType.InstallationModule, "modulo-de-instalacion", null)]
    [DataRow("Recarga (10 kg)", ProductType.Refill, "recarga-10-kg-3", 10)]
    [DataRow("¿¿??", ProductType.NewCylinderWithGas, "producto", 10)]
    public async Task TheAddressComesFromTheNameAndIsNeverUsedTwice(string name, ProductType type, string slug, int? weight)
    {
        Product? inserted = null;
        var products = GetMock<IProductRepository>();
        products.Setup(repository => repository.HasExisted("recarga-10-kg", CancellationToken)).ReturnsAsync(true);
        products.Setup(repository => repository.HasExisted("recarga-10-kg-2", CancellationToken)).ReturnsAsync(true);
        products.Setup(repository => repository.NextSortOrder(CancellationToken)).ReturnsAsync(4);
        products.Setup(repository => repository.Insert(It.IsAny<Product>())).Callback<Product>(product => inserted = product);
        GetMock<IPickupPointRepository>().Setup(points => points.GetAll(CancellationToken)).ReturnsAsync([]);

        var created = await Sut.Handle(
            new CreateProductCommand { Name = name, NameEnglish = "Kit", Description = "Descripción", DescriptionEnglish = "Description", Type = type, Price = 12.5m },
            CancellationToken);

        Assert.AreEqual((slug, name.Trim(), "Kit", true), (created.Slug, created.Name.Es, created.Name.En, created.IsActive));
        Assert.AreEqual((weight, 4, 12.5m), ((int?)inserted!.WeightKilograms, inserted.SortOrder, inserted.Price.Amount));
        VerifyCommitted();
    }
}
