using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Integration.Tests.Catalog;

/// <summary>Provincias, municipios, productos y puntos de entrega contra MySQL, con los datos iniciales.</summary>
[TestClass]
public sealed class TestCatalogPersistence : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Cienfuegos = CubaDivision.ProvinceId(6);
    private static readonly Guid Cruces = CubaDivision.MunicipalityId(6, 4);

    [TestMethod]
    public void TheDivisionHasEveryProvinceAndMunicipalityOfCuba()
    {
        Assert.AreEqual(168, CubaDivision.Rows.Count);
        Assert.AreEqual(16, CubaDivision.Provinces.Count);
        Assert.AreEqual(168, CubaDivision.Rows.Select(row => row.MunicipalityId).Distinct().Count());
        Assert.AreEqual(("Cienfuegos", "Cruces"), (CubaDivision.Rows.Single(row => row.MunicipalityId == Cruces).Province, CubaDivision.Rows.Single(row => row.MunicipalityId == Cruces).Municipality));
        Assert.AreEqual(7, Cruces.Version);
    }

    [TestMethod]
    public async Task MigrationsSeedProvincesAndMunicipalitiesWithoutService()
    {
        await using var context = await NewDatabase("comgas_catalog_division");

        Assert.AreEqual(16, await context.Set<Province>().CountAsync(CancellationToken));
        Assert.AreEqual(168, await context.Set<Municipality>().CountAsync(CancellationToken));
        Assert.AreEqual(0, await context.Set<Municipality>().CountAsync(municipality => municipality.IsActive, CancellationToken));
    }

    [TestMethod]
    public async Task SeederInsertsWhatIsMissingAndNeverOverwrites()
    {
        await using var context = await NewDatabase("comgas_catalog_seed");
        await Seeder(context).LoadAsync(CancellationToken);
        var refill = await new ProductRepository(context).FindBySlug("recarga-10kg", CancellationToken);
        refill!.UpdatePrice(Comgas.Domain.Common.Money.Dollars(45));
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await Seeder(context).LoadAsync(CancellationToken);

        Assert.AreEqual(3, await context.Set<Product>().CountAsync(CancellationToken));
        Assert.AreEqual(45, (await context.Set<Product>().AsNoTracking().SingleAsync(product => product.Slug == "recarga-10kg", CancellationToken)).Price.Amount);
        Assert.AreEqual(11, await context.Set<PickupPoint>().CountAsync(CancellationToken));
        Assert.AreEqual(10, await context.Set<Municipality>().CountAsync(municipality => municipality.IsActive, CancellationToken));
        var point = await new PickupPointRepository(context).FindByCode("CFG-ABR", CancellationToken);
        CollectionAssert.AreEqual(new[] { WeekDay.Wednesday, WeekDay.Friday }, point!.OpeningHours.Select(day => day.WeekDay).ToArray());
        Assert.AreEqual(3, point.AvailableProductIds.Count);
        Assert.AreEqual("COMGAS Abreus", point.Name);
        Assert.AreEqual("Dirección pendiente de confirmar, Abreus", point.Address);
        Assert.AreEqual(Guid.Parse("0193e2c0-0003-7000-8000-000000000007"), point.Id);
        Assert.AreEqual(Guid.Parse("0193e2c0-0002-7000-8000-000000000002"), refill.Id);
        var malTiempo = await new PickupPointRepository(context).FindByCode("CFG-CRU-MT", CancellationToken);
        Assert.AreEqual("COMGAS Mal Tiempo", malTiempo!.Name);
        Assert.AreEqual(2, malTiempo.AvailableProductIds.Count);
    }

    [TestMethod]
    public async Task TheSeedCommandLeavesOutTheDevelopmentExamples()
    {
        await using var context = await NewDatabase("comgas_catalog_seed_command");

        await Seeder(context).LoadAsync(includeDevelopmentOnly: false, CancellationToken);

        Assert.AreEqual(10, await context.Set<PickupPoint>().CountAsync(CancellationToken));
        Assert.IsNull(await new PickupPointRepository(context).FindByCode("CFG-CRU-MT", CancellationToken));
    }

    [TestMethod]
    public async Task ChangingTheHoursKeepsTheOldRowsAsDeleted()
    {
        await using var context = await NewDatabase("comgas_catalog_hours");
        await Seeder(context).LoadAsync(CancellationToken);
        var repository = new PickupPointRepository(context);
        var point = await repository.FindByCode("CFG-CRU", CancellationToken);
        var refill = (await new ProductRepository(context).FindBySlug("recarga-10kg", CancellationToken))!;

        point!.SetOpeningHours([new OpeningHours(WeekDay.Tuesday, new TimeOnly(9, 0), new TimeOnly(13, 0)), new OpeningHours(WeekDay.Thursday, new TimeOnly(9, 0), new TimeOnly(13, 0))]);
        point.SetAvailableProducts([refill.Id]);
        repository.Update(point);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using var check = await Context("comgas_catalog_hours");
        var reloaded = await new PickupPointRepository(check).GetById(point.Id, CancellationToken);
        CollectionAssert.AreEqual(new[] { WeekDay.Tuesday, WeekDay.Thursday }, reloaded.OpeningHours.Select(day => day.WeekDay).ToArray());
        Assert.AreEqual(new TimeOnly(9, 0), reloaded.OpeningHours[0].OpensAt);
        CollectionAssert.AreEqual(new[] { refill.Id }, reloaded.AvailableProductIds.ToArray());
        Assert.AreEqual(3, await check.Set<PickupPointOpeningHour>().IgnoreQueryFilters().CountAsync(day => day.PickupPointId == point.Id, CancellationToken));
    }

    [TestMethod]
    public async Task ReadRepositoryShowsOnlyWhatIsActiveAndCovered()
    {
        await using var context = await NewDatabase("comgas_catalog_read");
        await Seeder(context).LoadAsync(CancellationToken);
        var module = (await new ProductRepository(context).FindBySlug("modulo-instalacion", CancellationToken))!;
        module.Deactivate();
        var trinidad = (await new PickupPointRepository(context).FindByCode("SSP-TRI", CancellationToken))!;
        trinidad.Deactivate();
        await UnitOfWork(context).CommitAsync(CancellationToken);
        var catalog = new CatalogReadRepository(context);

        var products = await catalog.GetActiveProducts(CancellationToken);
        var refill = await catalog.FindActiveProductBySlug("recarga-10kg", CancellationToken);
        var provinces = await catalog.GetProvinces(CancellationToken);
        var municipalities = await catalog.GetMunicipalities(Cienfuegos, CancellationToken);
        var all = await catalog.GetActivePickupPoints(null, null, null, new DateOnly(2026, 12, 27), CancellationToken);
        var inCienfuegos = await catalog.GetActivePickupPoints(Cienfuegos, null, null, new DateOnly(2026, 12, 27), CancellationToken);
        var inCruces = await catalog.GetActivePickupPoints(null, Cruces, null, new DateOnly(2026, 12, 27), CancellationToken);
        var withRefill = await catalog.GetActivePickupPoints(null, null, refill!.ProductId, new DateOnly(2026, 12, 27), CancellationToken);
        var withModule = await catalog.GetActivePickupPoints(null, null, module.Id, new DateOnly(2026, 12, 27), CancellationToken);

        CollectionAssert.AreEqual(new[] { "cilindro-nuevo-10kg", "recarga-10kg" }, products.Select(product => product.Slug).ToArray());
        Assert.AreEqual(39m, refill.Price.Amount);
        Assert.AreEqual("USD", refill.Price.CurrencyId);
        Assert.AreEqual(10m, refill.WeightKilograms);
        Assert.IsNull(await catalog.FindActiveProductBySlug("modulo-instalacion", CancellationToken));
        Assert.AreEqual(16, provinces.Count);
        CollectionAssert.AreEquivalent(new[] { "Cienfuegos", "La Habana" }, provinces.Where(province => province.HasCoverage).Select(province => province.Name).ToArray());
        Assert.IsTrue(await catalog.ProvinceExists(Cienfuegos, CancellationToken));
        Assert.IsFalse(await catalog.ProvinceExists(Guid.CreateVersion7(), CancellationToken));
        Assert.AreEqual(8, municipalities.Count);
        Assert.IsTrue(municipalities.All(municipality => municipality.HasCoverage));
        Assert.AreEqual(2, municipalities.Single(municipality => municipality.Name == "Cruces").PickupPointsQuantity);
        Assert.AreEqual(9, municipalities.Sum(municipality => municipality.PickupPointsQuantity));
        Assert.AreEqual(10, all.Count);
        Assert.AreEqual(9, inCienfuegos.Count);
        CollectionAssert.AreEqual(new[] { "CFG-CRU", "CFG-CRU-MT" }, inCruces.Select(point => point.Code).ToArray());
        var cruces = inCruces[0];
        Assert.AreEqual("CFG-CRU", cruces.Code);
        Assert.AreEqual("Cruces", cruces.MunicipalityName);
        Assert.AreEqual("Cienfuegos", cruces.ProvinceName);
        Assert.IsTrue(cruces.IsProvisional);
        Assert.AreEqual("Dirección pendiente de confirmar, Cruces", cruces.Address);
        Assert.AreEqual(new OpeningHourDtoCheck(WeekDay.Tuesday, "08:00", "16:00"), new OpeningHourDtoCheck(cruces.OpeningHours.Single().WeekDay, cruces.OpeningHours.Single().OpensAt, cruces.OpeningHours.Single().ClosesAt));
        Assert.AreEqual(2, cruces.AvailableProductIds.Count);
        Assert.AreEqual(10, withRefill.Count);
        Assert.AreEqual(0, withModule.Count);
    }

    [TestMethod]
    public async Task MunicipalitiesWithoutActivePointsHaveNoCoverage()
    {
        await using var context = await NewDatabase("comgas_catalog_coverage");
        await Seeder(context).LoadAsync(CancellationToken);
        var trinidad = (await new PickupPointRepository(context).FindByCode("SSP-TRI", CancellationToken))!;
        trinidad.Deactivate();
        var cruces = (await new MunicipalityRepository(context).FindByName("Cienfuegos", "Cruces", CancellationToken))!;
        cruces.Deactivate();
        await UnitOfWork(context).CommitAsync(CancellationToken);
        var catalog = new CatalogReadRepository(context);

        var sanctiSpiritus = await catalog.GetMunicipalities(CubaDivision.ProvinceId(8), CancellationToken);
        var cienfuegos = await catalog.GetMunicipalities(Cienfuegos, CancellationToken);

        Assert.IsTrue(sanctiSpiritus.All(municipality => !municipality.HasCoverage && municipality.PickupPointsQuantity == 0));
        var crucesDto = cienfuegos.Single(municipality => municipality.Name == "Cruces");
        Assert.IsFalse(crucesDto.HasCoverage);
        Assert.AreEqual(0, crucesDto.PickupPointsQuantity);
        Assert.AreEqual("SSP-TRI", (await catalog.FindPickupPoint(trinidad.Id, CancellationToken))!.Code);
        Assert.IsNull(await catalog.FindPickupPoint(Guid.CreateVersion7(), CancellationToken));
        Assert.IsNull(await new MunicipalityRepository(context).FindByName("Cienfuegos", "Trinidad", CancellationToken));
    }

    [TestMethod]
    public async Task SeederFailsForUnknownMunicipalities()
    {
        await using var context = await NewDatabase("comgas_catalog_unknown");
        var municipalities = new Mock<IMunicipalityRepository>();
        var seeder = new ReferenceDataSeeder(UnitOfWork(context), new ProductRepository(context), municipalities.Object, new PickupPointRepository(context), NullLogger<ReferenceDataSeeder>.Instance);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => seeder.LoadAsync(CancellationToken));

        StringAssert.Contains(exception.Message, "Aguada de Pasajeros");
    }

    private ReferenceDataSeeder Seeder(ComgasDbContext context) =>
        new(UnitOfWork(context), new ProductRepository(context), new MunicipalityRepository(context), new PickupPointRepository(context), NullLogger<ReferenceDataSeeder>.Instance);

    private static UnitOfWork UnitOfWork(ComgasDbContext context)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        return new UnitOfWork(context, clock.Object, Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());
    }

    private async Task<ComgasDbContext> NewDatabase(string database)
    {
        var context = await Context(database);
        await context.Database.EnsureDeletedAsync(CancellationToken);
        await context.Database.MigrateAsync(CancellationToken);
        return context;
    }

    private static Task<ComgasDbContext> Context(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        return Task.FromResult(new ComgasDbContext(options.Options));
    }

    private sealed record OpeningHourDtoCheck(WeekDay WeekDay, string OpensAt, string ClosesAt);
}
