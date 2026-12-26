using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Common;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.Products;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Integration.Tests.Orders;

/// <summary>Pedidos, con sus líneas y eventos, y cilindros, contra MySQL.</summary>
[TestClass]
public sealed class TestOrderPersistence : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Cruces = CubaDivision.MunicipalityId(6, 4);
    private static readonly Guid CrucesPoint = Guid.Parse("0193e2c0-0003-7000-8000-000000000004");

    [TestMethod]
    public async Task OrdersAreStoredWithTheirLinesEventsAndSnapshots()
    {
        await using var context = await NewDatabase("comgas_orders_store");
        var contract = Family();
        new ContractRepository(context).Insert(contract);
        var point = await new PickupPointRepository(context).GetById(CrucesPoint, CancellationToken);
        var cylinder = (await new ProductRepository(context).FindBySlug("cilindro-nuevo-10kg", CancellationToken))!;
        var code = ReservationCode.Generate();
        var (order, token) = Order.Place(code, contract, point, new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), [(cylinder, 1)], 0, new PayerDetails("Ana Payer", "ana@example.com", "+34600000000", "es"), "es", "2026-12", Guid.CreateVersion7(), null, new PickupPerson(null, "Luis Mensajero", "88020254321", "+5358888888"));
        new OrderRepository(context).Insert(order);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using var check = await Context("comgas_orders_store");
        var repository = new OrderRepository(check);
        var found = await repository.FindByReservationCode(code, CancellationToken);
        var byKey = await repository.FindByIdempotencyKey(order.IdempotencyKey, CancellationToken);

        Assert.AreEqual(order.Id, found!.Id);
        Assert.AreEqual(order.Id, byKey!.Id);
        Assert.AreEqual(OrderStatus.Placed, found.Status);
        Assert.AreEqual(Money.Dollars(105), found.Total);
        Assert.AreEqual("cilindro-nuevo-10kg", found.Lines.Single().ProductSlug);
        Assert.AreEqual(ProductType.NewCylinderWithGas, found.Lines.Single().ProductType);
        Assert.AreEqual(OrderStatus.Placed, found.Events.Single().StatusTo);
        Assert.IsNull(found.Events.Single().StatusFrom);
        Assert.AreEqual("María Pérez García", found.Holder.FullName);
        Assert.AreEqual("+34600000000", found.Payer.Phone);
        Assert.AreEqual(new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), found.Pickup);
        Assert.AreEqual(new PickupPerson(null, "Luis Mensajero", "88020254321", "+5358888888"), found.Messenger);
        Assert.IsTrue(found.AcceptsAccessToken(token.Value));
        Assert.IsTrue(await repository.ReservationCodeExists(code, CancellationToken));
        Assert.IsFalse(await repository.ReservationCodeExists(ReservationCode.Generate(), CancellationToken));
        Assert.IsNull(await repository.FindByIdempotencyKey(Guid.CreateVersion7(), CancellationToken));
        Assert.AreEqual(CrucesPoint, (await new ContractRepository(check).GetById(contract.Id, CancellationToken)).PreferredPickupPointId);
    }

    [TestMethod]
    public async Task TheSameIdempotencyKeyCannotCreateTwoOrders()
    {
        await using var context = await NewDatabase("comgas_orders_key");
        var contract = Family();
        new ContractRepository(context).Insert(contract);
        var point = await new PickupPointRepository(context).GetById(CrucesPoint, CancellationToken);
        var cylinder = (await new ProductRepository(context).FindBySlug("cilindro-nuevo-10kg", CancellationToken))!;
        var key = Guid.CreateVersion7();
        var payer = new PayerDetails("Ana Payer", "ana@example.com", null, "es");
        new OrderRepository(context).Insert(Order.Place(ReservationCode.Generate(), contract, point, new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), [(cylinder, 1)], 0, payer, "es", "2026-12", key, null).Order);
        await UnitOfWork(context).CommitAsync(CancellationToken);
        new OrderRepository(context).Insert(Order.Place(ReservationCode.Generate(), contract, point, new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), [(cylinder, 1)], 0, payer, "es", "2026-12", key, null).Order);

        await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => UnitOfWork(context).CommitAsync(CancellationToken));
    }

    [TestMethod]
    public async Task CylindersAreFoundBySerialAndCountedByContract()
    {
        await using var context = await NewDatabase("comgas_orders_cylinders");
        var contract = Family();
        new ContractRepository(context).Insert(contract);
        var held = Cylinder.Register("ab-1", 10, 12.5m);
        held.AssignTo(contract.Id, null);
        var returned = Cylinder.Register("ab-2", 10, 12.5m);
        var cylinders = new CylinderRepository(context);
        cylinders.Insert(held);
        cylinders.Insert(returned);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await using var check = await Context("comgas_orders_cylinders");
        var repository = new CylinderRepository(check);

        Assert.AreEqual(1, await repository.CountHeldBy(contract.Id, CancellationToken));
        Assert.AreEqual("AB-1", (await repository.GetHeldBy(contract.Id, CancellationToken)).Single().SerialNumber);
        Assert.AreEqual(contract.Id, (await repository.FindBySerialNumber("AB-1", CancellationToken))!.ContractId);
        Assert.IsNull((await repository.FindBySerialNumber("AB-2", CancellationToken))!.ContractId);
        Assert.IsNull(await repository.FindBySerialNumber("AB-3", CancellationToken));
    }

    private static Contract Family() =>
        Contract.Create(
            ContractNumber.Create(2027, 1),
            new ContractDetails("María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Cruces, "Calle 1", "es"),
            true,
            "2026-12",
            Now,
            Guid.CreateVersion7());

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
