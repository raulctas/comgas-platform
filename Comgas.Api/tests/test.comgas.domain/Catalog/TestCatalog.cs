using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Domain.Tests.Catalog;

[TestClass]
public sealed class TestCatalog
{
    private static readonly OpeningHours MondayMorning = new(WeekDay.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0));

    [TestMethod]
    public void AProductChangesItsTextsAndStopsSellingWhenDeleted()
    {
        var product = Product.Create("x-1", new("X", "X", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(1), 1);
        var texts = new ProductTexts("Recarga", "Refill", "Gas", "Gas");
        product.UpdateTexts(texts);
        Assert.AreEqual(texts, product.Texts);
        Assert.ThrowsException<ArgumentException>(() => product.UpdateTexts(texts with { NameEnglish = " " }));

        product.Delete();

        Assert.IsTrue(product.Deleted);
        Assert.IsFalse(product.IsActive);
        Assert.AreEqual(false, product.Changes.Single().IsActiveTo);
    }

    [TestMethod]
    public void MoneyRoundsToCentsAndComparesByValue()
    {
        var price = new Money(39.005m, "usd");

        Assert.AreEqual(39.01m, price.Amount);
        Assert.AreEqual("USD", price.CurrencyId);
        Assert.AreEqual(Money.Dollars(39.01m), price);
        Assert.AreEqual("39.01 USD", price.ToString());
        Assert.ThrowsException<ArgumentException>(() => new Money(1, "US"));
        Assert.ThrowsException<ArgumentException>(() => new Money(1, " "));
    }

    [TestMethod]
    public void ProductKnowsWhatItIncludes()
    {
        var cylinder = Product.Create("cilindro-nuevo-10kg", new("Cilindro", "Cilindro", string.Empty, string.Empty), ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
        var refill = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2);
        var module = Product.Create("modulo-instalacion", new("Módulo", "Módulo", string.Empty, string.Empty), ProductType.InstallationModule, null, Money.Dollars(20), 3);

        Assert.IsTrue(cylinder.IncludesCylinder);
        Assert.IsFalse(cylinder.RequiresReturnedCylinder);
        Assert.IsTrue(refill.RequiresReturnedCylinder);
        Assert.IsFalse(refill.IncludesCylinder);
        Assert.IsFalse(module.IncludesCylinder || module.RequiresReturnedCylinder);
        Assert.IsNull(module.WeightKilograms);
        Assert.IsTrue(module.IsActive);
        Assert.AreEqual(3, module.SortOrder);
        Assert.AreEqual("Módulo", module.Texts.Name);
        Assert.AreEqual("modulo-instalacion", module.Slug);
        Assert.AreEqual(ProductType.InstallationModule, module.Type);
    }

    [TestMethod]
    public void ProductPricesArePositive()
    {
        var product = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2);

        product.UpdatePrice(Money.Dollars(41));
        var exception = Assert.ThrowsException<ComgasException>(() => product.UpdatePrice(Money.Dollars(0)));

        Assert.AreEqual(Money.Dollars(41), product.Price);
        Assert.AreEqual(ComgasErrors.ProductInvalidPrice, exception.ErrorType);
        Assert.ThrowsException<ComgasException>(() => Product.Create("x-1", new("X", "X", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(-1), 1));
        Assert.ThrowsException<ArgumentNullException>(() => product.UpdatePrice(null!));
        Assert.ThrowsException<ArgumentException>(() => Product.Create(" ", new("X", "X", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(1), 1));
        Assert.ThrowsException<ArgumentException>(() => Product.Create("x-1", new(" ", " ", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(1), 1));
    }

    [TestMethod]
    public void ProductsRecordEachRealChange()
    {
        var product = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2);

        product.UpdatePrice(Money.Dollars(39));
        product.Activate();
        Assert.AreEqual(0, product.Changes.Count, "Guardar lo mismo no es un cambio.");

        product.UpdatePrice(Money.Dollars(42));
        product.Deactivate();
        var (price, availability) = (product.Changes[0], product.Changes[1]);

        Assert.AreEqual(2, product.Changes.Count);
        Assert.AreEqual(product.Id, price.ProductId);
        Assert.AreEqual((39m, 42m, "USD"), (price.PriceFromAmount, price.PriceToAmount, price.CurrencyId));
        Assert.IsNull(price.IsActiveTo);
        Assert.IsFalse(availability.IsActiveTo);
        Assert.IsNull(availability.PriceToAmount);
        Assert.ThrowsException<ComgasException>(price.Delete);
    }

    [TestMethod]
    public void ProductsAndMunicipalitiesCanBeSwitchedOnAndOff()
    {
        var product = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2);
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");

        product.Deactivate();
        var productWasActive = product.IsActive;
        product.Activate();
        var municipalityStartedActive = municipality.IsActive;
        municipality.Activate();
        var municipalityActivated = municipality.IsActive;
        municipality.Deactivate();

        Assert.IsFalse(productWasActive);
        Assert.IsTrue(product.IsActive);
        Assert.IsFalse(municipalityStartedActive);
        Assert.IsTrue(municipalityActivated);
        Assert.IsFalse(municipality.IsActive);
        Assert.AreEqual("Cruces", municipality.Name);
        Assert.ThrowsException<ArgumentException>(() => new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), ""));
    }

    [TestMethod]
    public void ReferenceDataKeepsItsFixedIds()
    {
        var productId = Guid.CreateVersion7();
        var pointId = Guid.CreateVersion7();

        var product = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2, productId);
        var point = PickupPoint.Create("CFG-01", ActiveMunicipality(), Data([MondayMorning], [productId]), pointId);

        Assert.AreEqual(productId, product.Id);
        Assert.AreEqual(pointId, point.Id);
        Assert.AreEqual(pointId, point.OpeningHours.Single().PickupPointId);
    }

    [TestMethod]
    public void ProvincesStartActive()
    {
        var id = Guid.CreateVersion7();
        var province = new Province(id, "Cienfuegos");

        Assert.AreEqual(id, province.Id);
        Assert.AreEqual("Cienfuegos", province.Name);
        Assert.IsTrue(province.IsActive);
        Assert.ThrowsException<ArgumentException>(() => new Province(id, " "));
    }

    [TestMethod]
    public void CreateBuildsAProvisionalPointInAnActiveMunicipality()
    {
        var municipality = ActiveMunicipality();
        var product = Guid.CreateVersion7();

        var point = PickupPoint.Create(" cfg-01 ", municipality, Data([MondayMorning], [product, product]) with { Directions = " ", Phone = " +53 5 000 0000 " });

        Assert.AreEqual("CFG-01", point.Code);
        Assert.AreEqual(municipality.Id, point.MunicipalityId);
        Assert.AreEqual("Punto de Cruces", point.Name);
        Assert.AreEqual("Calle 1", point.Address);
        Assert.IsNull(point.Directions);
        Assert.AreEqual("+53 5 000 0000", point.Phone);
        Assert.AreEqual(22.34m, point.Latitude);
        Assert.AreEqual(-80.26m, point.Longitude);
        Assert.AreEqual(4, point.SortOrder);
        Assert.IsTrue(point.IsProvisional);
        Assert.IsTrue(point.IsActive);
        Assert.AreEqual(0, point.RowVersion);
        Assert.AreEqual(WeekDay.Monday, point.OpeningHours.Single().WeekDay);
        Assert.AreEqual(point.Id, point.OpeningHours.Single().PickupPointId);
        Assert.AreEqual(new TimeOnly(8, 0), point.OpeningHours.Single().OpensAt);
        Assert.AreEqual(new TimeOnly(12, 0), point.OpeningHours.Single().ClosesAt);
        CollectionAssert.AreEqual(new[] { product }, point.AvailableProductIds.ToArray());
        Assert.IsTrue(point.OffersProduct(product));
        Assert.IsFalse(point.OffersProduct(Guid.CreateVersion7()));
    }

    [TestMethod]
    public void CreateRefusesMunicipalitiesWithoutService()
    {
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Rodas");

        var exception = Assert.ThrowsException<ComgasException>(() => PickupPoint.Create("CFG-02", municipality, Data([MondayMorning], [])));

        Assert.AreEqual(ComgasErrors.MunicipalityNotActive, exception.ErrorType);
        Assert.ThrowsException<ArgumentNullException>(() => PickupPoint.Create("CFG-02", null!, Data([MondayMorning], [])));
        Assert.ThrowsException<ArgumentException>(() => PickupPoint.Create(" ", ActiveMunicipality(), Data([MondayMorning], [])));
    }

    [TestMethod]
    public void OpeningHoursNeedOneValidRangePerDay()
    {
        var point = PickupPoint.Create("CFG-01", ActiveMunicipality(), Data([MondayMorning], []));

        var none = Assert.ThrowsException<ComgasException>(() => point.SetOpeningHours([]));
        var reversed = Assert.ThrowsException<ComgasException>(() => point.SetOpeningHours([new OpeningHours(WeekDay.Friday, new TimeOnly(16, 0), new TimeOnly(8, 0))]));
        var repeated = Assert.ThrowsException<ComgasException>(() => point.SetOpeningHours([MondayMorning, MondayMorning]));

        Assert.AreEqual(ComgasErrors.InvalidOpeningHours, none.ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidOpeningHours, reversed.ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidOpeningHours, repeated.ErrorType);
        Assert.ThrowsException<ArgumentNullException>(() => point.SetOpeningHours(null!));
    }

    [TestMethod]
    public void NewHoursAndProductsReplaceTheOldOnes()
    {
        var kept = Guid.CreateVersion7();
        var removed = Guid.CreateVersion7();
        var added = Guid.CreateVersion7();
        var point = PickupPoint.Create("CFG-01", ActiveMunicipality(), Data([MondayMorning], [kept, removed]));

        point.SetOpeningHours([new OpeningHours(WeekDay.Saturday, new TimeOnly(9, 0), new TimeOnly(13, 0)), new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))]);
        point.SetAvailableProducts([added, kept]);

        CollectionAssert.AreEqual(new[] { WeekDay.Tuesday, WeekDay.Saturday }, point.OpeningHours.Select(day => day.WeekDay).ToArray());
        CollectionAssert.AreEquivalent(new[] { kept, added }, point.AvailableProductIds.ToArray());
        point.SetAvailableProducts([removed]);
        CollectionAssert.AreEqual(new[] { removed }, point.AvailableProductIds.ToArray());
        Assert.ThrowsException<ArgumentNullException>(() => point.SetAvailableProducts(null!));
        Assert.ThrowsException<ArgumentNullException>(() => point.Update(null!));
    }

    [TestMethod]
    public void InactivePointsOfferNothingAndDeletingAPointDeletesItsRows()
    {
        var product = Guid.CreateVersion7();
        var point = PickupPoint.Create("CFG-01", ActiveMunicipality(), Data([MondayMorning], [product]));

        point.Deactivate();
        var offeredWhileInactive = point.OffersProduct(product);
        point.Activate();
        point.Delete();

        Assert.IsFalse(offeredWhileInactive);
        Assert.IsTrue(point.IsActive);
        Assert.AreEqual(0, point.OpeningHours.Count);
        Assert.AreEqual(0, point.AvailableProductIds.Count);
    }

    private static Municipality ActiveMunicipality()
    {
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        return municipality;
    }

    private static PickupPointData Data(IReadOnlyCollection<OpeningHours> hours, IReadOnlyCollection<Guid> products) =>
        new(" Punto de Cruces ", " Calle 1 ", "Frente al parque", null, hours, products, 4, IsProvisional: true, 22.34m, -80.26m);
}
