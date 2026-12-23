using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Contracts;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Integration.Tests.Contracts;

/// <summary>Contratos, su secuencia de números y las lecturas que usa la compra, contra MySQL.</summary>
[TestClass]
public sealed class TestContractPersistence : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Cruces = CubaDivision.MunicipalityId(6, 4);
    private static readonly Guid CrucesPoint = Guid.Parse("0193e2c0-0003-7000-8000-000000000004");
    private static readonly Guid MalTiempo = Guid.Parse("0193e2c0-0003-7000-8000-000000000005");

    [TestMethod]
    public async Task ContractsAreStoredWithTheirValueObjects()
    {
        await using var context = await NewDatabase("comgas_contracts_store");
        var contract = Family(ContractNumber.Create(2027, 1), Guid.CreateVersion7());
        contract.PreferPickupPoint(MalTiempo);
        new ContractRepository(context).Insert(contract);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using var check = await Context("comgas_contracts_store");
        var repository = new ContractRepository(check);
        var found = await repository.FindByNumber(ContractNumber.Parse("CG-2027-000001-9"), CancellationToken);
        var byKey = await repository.FindByIdempotencyKey(contract.IdempotencyKey, CancellationToken);

        Assert.AreEqual(contract.Id, found!.Id);
        Assert.AreEqual(contract.Id, byKey!.Id);
        Assert.AreEqual("85010112345", found.NationalId.Value);
        Assert.AreEqual("+5351234567", found.Phone.Value);
        Assert.AreEqual(CustomerSegment.Family, found.Segment);
        Assert.IsNull(found.BusinessType);
        Assert.AreEqual(MalTiempo, found.PreferredPickupPointId);
        Assert.AreEqual(ContractStatus.Active, found.Status);
        Assert.IsNull(await repository.FindByNumber(ContractNumber.Create(2027, 2), CancellationToken));
        var columns = await check.Database
            .SqlQuery<string>($"SELECT CONCAT(Contract_Number, '|', ID_Customer_Segment, '|', ID_Contract_Status, '|', National_ID, '|', HEX(ID_Pickup_Point_Preferred)) AS Value FROM Contracts")
            .SingleAsync(CancellationToken);
        Assert.AreEqual("CG-2027-000001-9|1|1|85010112345|0193E2C0000370008000000000000005", columns);
    }

    [TestMethod]
    public async Task TheSameIdempotencyKeyCannotCreateTwoContracts()
    {
        await using var context = await NewDatabase("comgas_contracts_key");
        var key = Guid.CreateVersion7();
        new ContractRepository(context).Insert(Family(ContractNumber.Create(2027, 1), key));
        await UnitOfWork(context).CommitAsync(CancellationToken);
        new ContractRepository(context).Insert(Family(ContractNumber.Create(2027, 2), key));

        await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => UnitOfWork(context).CommitAsync(CancellationToken));
    }

    [TestMethod]
    public async Task TheSequenceGivesConsecutiveNumbersPerYear()
    {
        await using var context = await NewDatabase("comgas_contracts_sequence");
        var sequence = new ContractNumberSequence(context);

        var first = await sequence.Next(2027, CancellationToken);
        var second = await sequence.Next(2027, CancellationToken);
        var otherYear = await sequence.Next(2028, CancellationToken);
        int insideTransaction;
        await using (var transaction = await context.Database.BeginTransactionAsync(CancellationToken))
        {
            insideTransaction = await sequence.Next(2027, CancellationToken);
            await transaction.CommitAsync(CancellationToken);
        }

        Assert.AreEqual(1, first);
        Assert.AreEqual(2, second);
        Assert.AreEqual(1, otherYear);
        Assert.AreEqual(3, insideTransaction);
    }

    [TestMethod]
    public async Task ConcurrentContractsNeverShareANumber()
    {
        await using var setup = await NewDatabase("comgas_contracts_concurrent");

        var numbers = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var context = await Context("comgas_contracts_concurrent");
            return await new ContractNumberSequence(context).Next(2027, CancellationToken);
        }));

        CollectionAssert.AreEquivalent(Enumerable.Range(1, 8).ToArray(), numbers);
    }

    [TestMethod]
    public async Task SuggestedPointIsThePreferredOneWhileItIsActive()
    {
        await using var context = await NewDatabase("comgas_contracts_suggest");
        var catalog = new CatalogReadRepository(context);

        var preferred = await catalog.SuggestPickupPoint(Cruces, MalTiempo, CancellationToken);
        var first = await catalog.SuggestPickupPoint(Cruces, null, CancellationToken);
        var elsewhere = await catalog.SuggestPickupPoint(Cruces, Guid.CreateVersion7(), CancellationToken);
        var none = await catalog.SuggestPickupPoint(CubaDivision.MunicipalityId(16, 1), null, CancellationToken);
        var location = await catalog.FindMunicipalityLocation(Cruces, CancellationToken);

        Assert.AreEqual(MalTiempo, preferred);
        Assert.AreEqual(CrucesPoint, first);
        Assert.AreEqual(CrucesPoint, elsewhere);
        Assert.IsNull(none);
        Assert.AreEqual(new Comgas.Application.Business.Catalog.MunicipalityLocationDto(Cruces, "Cruces", CubaDivision.ProvinceId(6), "Cienfuegos"), location);
        Assert.IsNull(await catalog.FindMunicipalityLocation(Guid.CreateVersion7(), CancellationToken));
        Assert.AreEqual(CrucesPoint, (await catalog.FindPickupPoint(CrucesPoint, CancellationToken))!.PickupPointId);
        Assert.IsNull(await catalog.FindPickupPoint(Guid.CreateVersion7(), CancellationToken));
    }

    private static Contract Family(ContractNumber number, Guid key) =>
        Contract.Create(
            number,
            new ContractDetails(CustomerSegment.Family, null, null, null, "María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Cruces, "Calle 1", "es"),
            true,
            "2026-12",
            Now,
            key);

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
        await new ReferenceDataSeeder(UnitOfWork(context), new ProductRepository(context), new MunicipalityRepository(context), new PickupPointRepository(context), NullLogger<ReferenceDataSeeder>.Instance)
            .LoadAsync(CancellationToken);
        return context;
    }

    private static Task<ComgasDbContext> Context(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        return Task.FromResult(new ComgasDbContext(options.Options));
    }
}
