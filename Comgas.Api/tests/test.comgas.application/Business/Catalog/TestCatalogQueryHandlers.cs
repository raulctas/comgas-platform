using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Catalog.Queries;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Products;
using Moq;

namespace Comgas.Application.Tests.Business.Catalog;

[TestClass]
public sealed class TestGetProductsQueryHandler : QueryHandlerTesterBase<GetProductsQueryHandler>
{
    [TestMethod]
    public async Task HandleReturnsTheActiveProducts()
    {
        IReadOnlyList<ProductDto> products = [new(Guid.CreateVersion7(), "recarga-10kg", ProductType.Refill, 10, new MoneyDto(39, "USD"))];
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetActiveProducts(CancellationToken)).ReturnsAsync(products);

        Assert.AreSame(products, await Sut.Handle(new GetProductsQuery(), CancellationToken));
    }
}

[TestClass]
public sealed class TestGetProductBySlugQueryHandler : QueryHandlerTesterBase<GetProductBySlugQueryHandler>
{
    [TestMethod]
    public async Task HandleReturnsTheProduct()
    {
        var product = new ProductDto(Guid.CreateVersion7(), "recarga-10kg", ProductType.Refill, 10, new MoneyDto(39, "USD"));
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindActiveProductBySlug("recarga-10kg", CancellationToken)).ReturnsAsync(product);

        Assert.AreSame(product, await Sut.Handle(new GetProductBySlugQuery("recarga-10kg"), CancellationToken));
    }

    [TestMethod]
    public async Task HandleThrowsNotFoundWhenThereIsNoActiveProduct()
    {
        GetMock<ICatalogReadRepository>();

        var exception = await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new GetProductBySlugQuery("gone"), CancellationToken));

        Assert.AreEqual("Product", exception.EntityName);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestGetProvincesQueryHandler : QueryHandlerTesterBase<GetProvincesQueryHandler>
{
    [TestMethod]
    public async Task HandleReturnsTheProvinces()
    {
        IReadOnlyList<ProvinceDto> provinces = [new(Guid.CreateVersion7(), "Cienfuegos", true)];
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetProvinces(CancellationToken)).ReturnsAsync(provinces);

        Assert.AreSame(provinces, await Sut.Handle(new GetProvincesQuery(), CancellationToken));
    }
}

[TestClass]
public sealed class TestGetMunicipalitiesByProvinceIdQueryHandler : QueryHandlerTesterBase<GetMunicipalitiesByProvinceIdQueryHandler>
{
    [TestMethod]
    public async Task HandleReturnsTheMunicipalitiesOfTheProvince()
    {
        var provinceId = Guid.CreateVersion7();
        IReadOnlyList<MunicipalityDto> municipalities = [new(Guid.CreateVersion7(), "Cruces", true, 1)];
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.ProvinceExists(provinceId, CancellationToken)).ReturnsAsync(true);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetMunicipalities(provinceId, CancellationToken)).ReturnsAsync(municipalities);

        Assert.AreSame(municipalities, await Sut.Handle(new GetMunicipalitiesByProvinceIdQuery(provinceId), CancellationToken));
    }

    [TestMethod]
    public async Task HandleThrowsNotFoundForUnknownProvinces()
    {
        GetMock<ICatalogReadRepository>();

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new GetMunicipalitiesByProvinceIdQuery(Guid.CreateVersion7()), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestGetPickupPointsQueryHandler : QueryHandlerTesterBase<GetPickupPointsQueryHandler>
{
    [TestMethod]
    public async Task HandlePassesTheFilters()
    {
        var provinceId = Guid.CreateVersion7();
        var productId = Guid.CreateVersion7();
        IReadOnlyList<PickupPointDto> points = [];
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetActivePickupPoints(provinceId, null, productId, CancellationToken)).ReturnsAsync(points);

        Assert.AreSame(points, await Sut.Handle(new GetPickupPointsQuery(provinceId, null, productId), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public void QueryNeedsAProvinceOrAMunicipality()
    {
        var context = new ValidationContext(new object());

        var none = new GetPickupPointsQuery(null, null, Guid.CreateVersion7()).Validate(context).Single();

        CollectionAssert.AreEqual(new[] { "ProvinceId", "MunicipalityId" }, none.MemberNames.ToArray());
        Assert.AreEqual(0, new GetPickupPointsQuery(Guid.CreateVersion7(), null, null).Validate(context).Count());
        Assert.AreEqual(0, new GetPickupPointsQuery(null, Guid.CreateVersion7(), null).Validate(context).Count());
    }
}
