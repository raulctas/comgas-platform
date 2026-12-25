using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Integration.Tests.Contracts;

/// <summary>Contratos, su secuencia de números y las lecturas que usa la compra, contra MySQL.</summary>
[TestClass]
public sealed class TestContractPersistence : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Cruces = CubaDivision.MunicipalityId(6, 4);
    private static readonly Guid MalTiempo = Guid.Parse("0193e2c0-0003-7000-8000-000000000005");

    [TestMethod]
    public async Task ContractsAreStoredWithTheirValueObjects()
    {
        await using var context = await NewDatabase("comgas_contracts_store");
        var contract = Family(ContractNumber.Create(2027, 1), Guid.CreateVersion7());
        contract.Prefer(MalTiempo, null);
        contract.AssignTo(await NewCustomer(context, "maria@example.com"));
        new ContractRepository(context).Insert(contract);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using var check = await Context("comgas_contracts_store");
        var repository = new ContractRepository(check);
        var found = await repository.FindByNumber(ContractNumber.Parse("CG-2027-000001-9"), CancellationToken);
        var byKey = await repository.FindByIdempotencyKey(contract.IdempotencyKey, CancellationToken);

        Assert.AreEqual(contract.Id, found!.Id);
        Assert.AreEqual(contract.Id, byKey!.Id);
        Assert.AreEqual("85010112345", found.NationalId!.Value);
        Assert.AreEqual("+5351234567", found.Phone!.Value);
        Assert.AreEqual(MalTiempo, found.PreferredPickupPointId);
        Assert.AreEqual(ContractStatus.Active, found.Status);
        Assert.AreEqual(contract.Id, (await repository.FindByOwner(contract.OwnerUserId!.Value, CancellationToken))!.Id);
        Assert.IsNull(await repository.FindByOwner(Guid.CreateVersion7(), CancellationToken));
        Assert.IsNull(await repository.FindByNumber(ContractNumber.Create(2027, 2), CancellationToken));
        var columns = await check.Database
            .SqlQuery<string>($"SELECT CONCAT(Contract_Number, '|', ID_Contract_Status, '|', National_ID, '|', HEX(ID_Pickup_Point_Preferred)) AS Value FROM Contracts")
            .SingleAsync(CancellationToken);
        Assert.AreEqual("CG-2027-000001-9|1|85010112345|0193E2C0000370008000000000000005", columns);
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
    public async Task ACustomerHasOneContract()
    {
        await using var context = await NewDatabase("comgas_contracts_owner");
        var owner = await NewCustomer(context, "lucia@example.com");
        foreach (var sequence in new[] { 1, 2 })
        {
            var contract = Family(ContractNumber.Create(2027, sequence), Guid.CreateVersion7());
            contract.AssignTo(owner);
            new ContractRepository(context).Insert(contract);
        }

        await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => UnitOfWork(context).CommitAsync(CancellationToken));
    }

    [TestMethod]
    public async Task ContactsAreListedByNameAndDoNotRepeatTheirNationalId()
    {
        await using var context = await NewDatabase("comgas_contacts");
        var owner = await NewCustomer(context, "lucia@example.com");
        var other = await NewCustomer(context, "otra@example.com");
        var repository = new ContactRepository(context);
        var pedro = Contact(owner, "Pedro Gómez", "90010154321");
        repository.Insert(pedro);
        repository.Insert(Contact(owner, "María Pérez", "85010112345"));
        repository.Insert(Contact(other, "Pedro Gómez", "90010154321"));
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using (var check = await Context("comgas_contacts"))
        {
            CollectionAssert.AreEqual(new[] { "María Pérez", "Pedro Gómez" }, (await new ContactRepository(check).GetByOwner(owner, CancellationToken)).Select(contact => contact.FullName).ToArray());
            new ContactRepository(check).Insert(Contact(owner, "Otro Pedro", "90010154321"));
            await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => UnitOfWork(check).CommitAsync(CancellationToken));
        }

        // Borrado, se puede volver a añadir.
        pedro.Delete();
        await UnitOfWork(context).CommitAsync(CancellationToken);
        repository.Insert(Contact(owner, "Pedro Gómez", "90010154321"));
        await UnitOfWork(context).CommitAsync(CancellationToken);
        Assert.AreEqual(2, (await repository.GetByOwner(owner, CancellationToken)).Count);

        // El borrado es lógico: sigue guardado, con la fecha, aunque no aparezca en su lista.
        var deleted = await context.Set<Contact>().IgnoreQueryFilters().AsNoTracking().SingleAsync(contact => contact.Id == pedro.Id, CancellationToken);
        Assert.IsTrue(deleted.Deleted);
        Assert.IsNotNull(deleted.DeletedAt);
    }

    /// <summary>De varios contratos por cuenta a uno, con sus titulares como contactos.</summary>
    [TestMethod]
    public async Task TheMigrationKeepsOneContractPerCustomerAndMakesContactsOfTheHolders()
    {
        const string Name = "comgas_contacts_migration";
        Guid owner, kept, orderId;
        await using (var context = await NewDatabase(Name))
        {
            owner = await NewCustomer(context, "lucia@example.com");
            var contract = Family(ContractNumber.Create(2027, 1), Guid.CreateVersion7());
            contract.AssignTo(owner);
            new ContractRepository(context).Insert(contract);
            var point = await new PickupPointRepository(context).GetById(MalTiempo, CancellationToken);
            var product = (await new ProductRepository(context).FindBySlug("cilindro-nuevo-10kg", CancellationToken))!;
            var (order, _) = Order.Place(ReservationCode.Generate(), contract, point, new PickupPerson(null, "x", "90010154321", "+5359999999"), [(product, 1)], 0, new PayerDetails("Ana", "ana@example.com", null, "ES"), "es", "v", Guid.CreateVersion7(), owner);
            new OrderRepository(context).Insert(order);
            await UnitOfWork(context).CommitAsync(CancellationToken);
            (kept, orderId) = (contract.Id, order.Id);

            await context.GetService<IMigrator>().MigrateAsync("20261224061428_AddRefunds", CancellationToken);
            // Otros dos: el de su hermano, suspendido, y otro de María. El pedido es del hermano, que lo recoge él mismo.
            foreach (var (number, nationalId, holder, status) in new[] { ("CG-2027-000002-7", "90010154321", "Pedro Gómez", 2), ("CG-2027-000003-5", "85010112345", "María Pérez García", 1) })
            {
                await context.Database.ExecuteSqlAsync(
                    $"INSERT INTO Contracts (ID_Contract, Contract_Number, Holder_Full_Name, National_ID, Phone, Email, Address, ID_Municipality, ID_Customer_Segment, ID_Contract_Status, Language_Code, Terms_Accepted_At, Terms_Version, Terms_Language_Code, Idempotency_Key, ID_User_Owner, Row_Version, Created_At, Deleted) SELECT UUID_TO_BIN(UUID()), {number}, {holder}, {nationalId}, '+5359999999', Email, Address, ID_Municipality, 1, {status}, 'es', DATE_ADD(Terms_Accepted_At, INTERVAL 1 DAY), 'v', 'es', UUID_TO_BIN(UUID()), ID_User_Owner, 0, Created_At, 0 FROM Contracts WHERE ID_Contract = {kept}",
                    CancellationToken);
            }

            await context.Database.ExecuteSqlAsync(
                $"UPDATE Orders SET ID_Contract = (SELECT ID_Contract FROM Contracts WHERE Contract_Number = 'CG-2027-000002-7'), Holder_Full_Name = 'Pedro Gómez', Holder_National_ID = '90010154321', Holder_Phone = '+5359999999', Pickup_Full_Name = NULL, Pickup_National_ID = NULL",
                CancellationToken);
            await context.Database.MigrateAsync(CancellationToken);
        }

        await using var check = await Context(Name);
        var contracts = await check.Set<Contract>().ToListAsync(CancellationToken);
        Assert.AreEqual((kept, "Lucía Rodríguez", "lucia@example.com", null), (contracts.Single().Id, contracts[0].HolderFullName, contracts[0].Email, contracts[0].NationalId));
        var contacts = await new ContactRepository(check).GetByOwner(owner, CancellationToken);
        CollectionAssert.AreEqual(new[] { "María Pérez García 85010112345", "Pedro Gómez 90010154321" }, contacts.Select(contact => $"{contact.FullName} {contact.NationalId}").ToArray());
        var saved = await new OrderRepository(check).GetById(orderId, CancellationToken);
        Assert.AreEqual(kept, saved.ContractId);
        Assert.AreEqual(new PickupPerson(contacts[1].Id, "Pedro Gómez", "90010154321", "+5359999999"), saved.Pickup);
    }

    /// <summary>Los contratos de negocio pasan a ser como los demás; después se borran sus columnas.</summary>
    [TestMethod]
    public async Task TheMigrationsClearAndThenDropTheBusinessData()
    {
        const string Name = "comgas_business_migration";
        await using var context = await NewDatabase(Name);
        new ContractRepository(context).Insert(Family(ContractNumber.Create(2027, 1), Guid.CreateVersion7()));
        await UnitOfWork(context).CommitAsync(CancellationToken);
        await context.GetService<IMigrator>().MigrateAsync("20261225123210_AddContacts", CancellationToken);
        await context.Database.ExecuteSqlAsync($"UPDATE Contracts SET ID_Customer_Segment = 2, ID_Business_Type = 4, Business_Name = 'Hostal Sol', Tax_ID = '123'", CancellationToken);

        await context.GetService<IMigrator>().MigrateAsync("20261225153245_RemoveBusinessCustomers", CancellationToken);
        new ContractRepository(context).Insert(Family(ContractNumber.Create(2027, 2), Guid.CreateVersion7()));
        await UnitOfWork(context).CommitAsync(CancellationToken);

        var rows = await context.Database
            .SqlQuery<string>($"SELECT CONCAT_WS('|', ID_Customer_Segment, ID_Business_Type, Business_Name, Tax_ID) AS Value FROM Contracts")
            .ToListAsync(CancellationToken);
        CollectionAssert.AreEqual(new[] { "1", "1" }, rows);

        await context.Database.MigrateAsync(CancellationToken);
        var left = await context.Database
            .SqlQuery<int>($"SELECT CAST(COUNT(*) AS SIGNED) AS Value FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = {Name} AND (COLUMN_NAME LIKE '%Business%' OR COLUMN_NAME LIKE '%Segment%' OR (TABLE_NAME = 'Contracts' AND COLUMN_NAME = 'Tax_ID'))")
            .SingleAsync(CancellationToken);
        Assert.AreEqual(0, left);
        Assert.AreEqual(2, await context.Set<Contract>().CountAsync(CancellationToken));
    }

    private static Contact Contact(Guid owner, string name, string nationalId) => new(owner, name, new NationalId(nationalId), new PhoneNumber("+5351234567"));

    private static async Task<Guid> NewCustomer(ComgasDbContext context, string email)
    {
        var customer = User.RegisterCustomer(email, "Lucía Rodríguez", "hash", null, "ES", "es", "2026-12", Now);
        new UserRepository(context).Insert(customer);
        await UnitOfWork(context).CommitAsync(CancellationToken.None);
        return customer.Id;
    }

    private static Contract Family(ContractNumber number, Guid key) =>
        Contract.Create(
            number,
            new ContractDetails("María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Cruces, "Calle 1", "es"),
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
