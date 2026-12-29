using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Comgas.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Integration.Tests.Orders;

/// <summary>comgas.host create-sample-orders y delete-sample-orders, contra MySQL.</summary>
[TestClass]
public sealed class TestSampleOrders : IntegrationTesterBase
{
    private const string Database = "comgas_sample_orders";
    private const string CustomerEmail = "cliente@comgas.example";
    private static readonly DateTime Now = new(2027, 1, 20, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task TheyCoverEveryStatusAndAreRemovedWithoutTouchingAnythingElse()
    {
        await using (var context = await NewDatabase(Database))
        {
            Assert.AreEqual(16, await Samples(context).CreateAsync(null, CancellationToken));
        }

        await using (var context = Context(Database))
        {
            var orders = await context.Set<Order>().Include(order => order.Lines).Include(order => order.Events).AsNoTracking().ToListAsync(CancellationToken);
            CollectionAssert.AreEquivalent(Enum.GetValues<OrderStatus>(), orders.Select(order => order.Status).Distinct().ToArray());
            Assert.AreEqual(2, orders.Count(order => order.NotCollectedAt is not null));
            Assert.AreEqual(0, await context.Set<OutboxEmail>().CountAsync(CancellationToken), "No avisa a nadie.");
            foreach (var order in orders)
            {
                Assert.AreEqual(1, order.Lines.Count);
                Assert.IsTrue(order.CreatedAt < Now && order.Events.All(item => item.CreatedAt <= Now), $"{order.Status}: nada en el futuro.");
                Assert.AreEqual(order.Status, order.Events.Where(item => item.StatusTo is not null).MaxBy(item => item.CreatedAt)!.StatusTo);
                Assert.AreEqual(order.Status is not (OrderStatus.Placed or OrderStatus.Cancelled), order.PaidAt is not null);
                Assert.AreEqual(order.PaidAt is not null, order.ProtectedPickupCode is not null);
            }

            // Cada recarga por recoger tiene sus vacíos. Se entrega una; el cilindro que da pasa después por un pedido de verdad.
            var refill = (await new OrderRepository(context).FindByReservationCode(orders.First(order => order.Status == OrderStatus.ReadyForPickup && order.ExpectedReturnedCylindersQuantity == 1).ReservationCode, CancellationToken))!;
            var empties = await context.Set<Cylinder>().Where(cylinder => cylinder.ContractId == refill.ContractId).Take(1).ToListAsync(CancellationToken);
            StringAssert.StartsWith(empties.Single().SerialNumber, "EJEMPLO-");
            var (used, unused) = (Cylinder.Register("REAL-1", 10, 12.5m), Cylinder.Register("REAL-2", 10, 12.5m));
            context.AddRange(used, unused);
            refill.Deliver([(used, 22.5m)], empties, Now);
            var newCylinder = (await new OrderRepository(context).FindByReservationCode(orders.First(order => order.NotCollectedAt is not null && order.ExpectedReturnedCylindersQuantity == 0).ReservationCode, CancellationToken))!;
            newCylinder.Deliver([(unused, 22.5m)], [], Now);

            // Un pedido de verdad sobre un contrato de ejemplo: ni él ni su contrato se borran.
            var contract = await context.Set<Contract>().FirstAsync(CancellationToken);
            var point = (await new PickupPointRepository(context).FindByCode("CFG-CRU", CancellationToken))!;
            var product = (await new ProductRepository(context).FindBySlug("modulo-instalacion", CancellationToken))!;
            var payer = new PayerDetails("Ana Payer", "ana@example.com", null, "ES");
            var (real, _) = Order.Place(ReservationCode.Generate(), contract, point, new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), [(product, 1)], 0, payer, "es", "2026-12", Guid.CreateVersion7(), null);
            new OrderRepository(context).Insert(real);
            await UnitOfWork(context).CommitAsync(CancellationToken);
            used.ReturnFrom(refill.ContractId);
            await context.Database.ExecuteSqlAsync(
                $"INSERT INTO OrderDeliveryCylinders (ID_Order_Delivery_Cylinder, ID_Order, ID_Cylinder, Serial_Number, ID_Delivery_Cylinder_Direction, Created_At, Deleted) VALUES ({Guid.CreateVersion7()}, {real.Id}, {used.Id}, 'REAL-1', 2, {Now}, 0)",
                CancellationToken);
            // Un pedido de ejemplo con un pago también se borra.
            var unpaid = orders.First(order => order.Status == OrderStatus.Placed);
            new PaymentRepository(context).Insert(Payment.Start(unpaid.Id, unpaid.Total, PaymentProvider.Fake));
            await UnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using (var context = Context(Database))
        {
            Assert.AreEqual(16, await Samples(context).CreateAsync(" ", CancellationToken), "Repetirlo los sustituye.");
            Assert.AreEqual(17, await context.Set<Order>().CountAsync(CancellationToken));
            Assert.AreEqual(5, await context.Set<Contract>().CountAsync(CancellationToken));
        }

        await using (var context = Context(Database))
        {
            Assert.AreEqual(16, await Samples(context).DeleteAsync(CancellationToken));
            Assert.AreEqual(0, await Samples(context).DeleteAsync(CancellationToken));
            Assert.AreEqual(1, await context.Set<Order>().CountAsync(CancellationToken));
            Assert.AreEqual(1, await context.Set<Contract>().CountAsync(CancellationToken));
            Assert.AreEqual(1, await context.Set<OrderLine>().CountAsync(CancellationToken));
            var kept = await context.Set<Cylinder>().SingleAsync(CancellationToken);
            Assert.AreEqual(("REAL-1", null), (kept.SerialNumber, kept.LastOrderId));
        }
    }

    [TestMethod]
    public async Task WithACustomerTwoOrdersGoToTheirAccountAndTheirContractDoesNotChange()
    {
        await using var context = await NewDatabase("comgas_sample_orders_customer");
        var customer = User.RegisterCustomer(CustomerEmail, "Lucía Rodríguez", "hash", null, "ES", "es", "2026-12", Now);
        new UserRepository(context).Insert(customer);
        await UnitOfWork(context).CommitAsync(CancellationToken);
        await Fails(context, CustomerEmail, "active contract");
        await Fails(context, "nadie@comgas.example", "no customer");

        var details = new ContractDetails("Lucía Rodríguez", new NationalId("85010112345"), new PhoneNumber("+5351234567"), CustomerEmail, CubaDivision.MunicipalityId(3, 2), "Calle 1", "es");
        var contract = Contract.Create(ContractNumber.Create(2027, 900), details, true, "2026-12", Now, Guid.CreateVersion7());
        contract.AssignTo(customer.Id);
        new ContractRepository(context).Insert(contract);
        await UnitOfWork(context).CommitAsync(CancellationToken);
        context.ChangeTracker.Clear();

        Assert.AreEqual(18, await Samples(context).CreateAsync(" Cliente@Comgas.Example ", CancellationToken));

        await using var check = Context("comgas_sample_orders_customer");
        var own = await check.Set<Order>().Where(order => order.CustomerUserId == customer.Id).ToListAsync(CancellationToken);
        CollectionAssert.AreEquivalent(new[] { OrderStatus.Placed, OrderStatus.ReadyForPickup }, own.Select(order => order.Status).ToArray());
        Assert.IsTrue(own.TrueForAll(order => order.ContractId == contract.Id));
        Assert.IsNull((await check.Set<Contract>().SingleAsync(item => item.Id == contract.Id, CancellationToken)).PreferredPickupPointId);

        Assert.AreEqual(18, await Samples(check).DeleteAsync(CancellationToken));
        Assert.AreEqual(contract.Id, (await check.Set<Contract>().AsNoTracking().SingleAsync(CancellationToken)).Id);
    }

    [TestMethod]
    public async Task TheOrdersOfTheTestAccountAreRemovedWithTheirPaymentsAndCylinders()
    {
        const string database = "comgas_test_orders";
        await using (var context = await NewDatabase(database))
        {
            await Samples(context).CreateAsync(null, CancellationToken);
        }

        await using (var context = Context(database))
        {
            // Los de prueba cuentan en «Inicio» como los demás.
            var dashboard = new ManagedOrderReadRepository(context, Clock());
            var before = await dashboard.GetStatusCounts(null, CancellationToken);
            await context.Set<Order>().Where(order => order.Status == OrderStatus.InWarehouse).ExecuteUpdateAsync(update => update.SetProperty(order => order.IsTest, true), CancellationToken);
            var after = await dashboard.GetStatusCounts(null, CancellationToken);
            Assert.AreEqual((16, 16), (before.Sum(item => item.OrdersQuantity), after.Sum(item => item.OrdersQuantity)));
            Assert.AreEqual(before.Sum(item => item.DelayedQuantity), after.Sum(item => item.DelayedQuantity));
            await context.Set<Order>().ExecuteUpdateAsync(update => update.SetProperty(order => order.IsTest, false), CancellationToken);

            // Uno entregado y devuelto en parte, como si fuera de la cuenta de prueba.
            var codes = await context.Set<Order>()
                .Where(order => order.Status == OrderStatus.ReadyForPickup && order.ExpectedReturnedCylindersQuantity == 0 && order.NotCollectedAt != null)
                .Select(order => order.ReservationCode).ToListAsync(CancellationToken);
            var order = (await new OrderRepository(context).FindByReservationCode(codes.Single(), CancellationToken))!;
            order.MarkAsTest();
            var cylinder = Cylinder.Register("PRUEBA-1", 10, 12.5m);
            context.Add(cylinder);
            order.Deliver([(cylinder, 22.5m)], [], Now);
            var charge = Payment.Start(order.Id, order.Total, PaymentProvider.Fake);
            charge.Complete(true, "FAKE-1", order.Total, "{}", Now);
            var payments = new PaymentRepository(context);
            payments.Insert(charge);
            await UnitOfWork(context).CommitAsync(CancellationToken);
            payments.Insert(charge.StartRefund(5));
            await UnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using (var context = Context(database))
        {
            var contracts = await context.Set<Contract>().CountAsync(CancellationToken);
            var cylinders = await context.Set<Cylinder>().CountAsync(CancellationToken);
            Assert.AreEqual(1, await Samples(context).DeleteTestOrdersAsync(CancellationToken));
            Assert.AreEqual(0, await Samples(context).DeleteTestOrdersAsync(CancellationToken));
            Assert.AreEqual(15, await context.Set<Order>().CountAsync(CancellationToken));
            Assert.AreEqual(0, await context.Set<Payment>().CountAsync(CancellationToken));
            Assert.AreEqual(contracts, await context.Set<Contract>().CountAsync(CancellationToken));
            Assert.AreEqual(cylinders - 1, await context.Set<Cylinder>().CountAsync(CancellationToken));
            Assert.IsFalse(await context.Set<Cylinder>().AnyAsync(item => item.SerialNumber == "PRUEBA-1", CancellationToken));
        }
    }

    [TestMethod]
    public async Task InProductionTheyAreRefused()
    {
        await using var context = Context(SampleOrders.ProductionDatabase);

        var create = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Samples(context).CreateAsync(null, CancellationToken));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Samples(context).DeleteAsync(CancellationToken));

        StringAssert.Contains(create.Message, "production");
    }

    private async Task Fails(ComgasDbContext context, string email, string message)
    {
        var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Samples(context).CreateAsync(email, CancellationToken));
        StringAssert.Contains(error.Message, message);
    }

    private static IDateTimeProvider Clock()
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        return clock.Object;
    }

    private static SampleOrders Samples(ComgasDbContext context) => new(
        context,
        new ContractRepository(context),
        new ContractNumberGenerator(new ContractNumberSequence(context)),
        new ProductRepository(context),
        new PickupPointRepository(context),
        new UserRepository(context),
        new PickupCodes(new DataProtectionSecretProtector(new EphemeralDataProtectionProvider())),
        Clock());

    private static UnitOfWork UnitOfWork(ComgasDbContext context) =>
        new(context, Clock(), Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());

    private async Task<ComgasDbContext> NewDatabase(string database)
    {
        var context = Context(database);
        await context.Database.EnsureDeletedAsync(CancellationToken);
        await context.Database.MigrateAsync(CancellationToken);
        var seeder = new ReferenceDataSeeder(
            UnitOfWork(context),
            new ProductRepository(context),
            new MunicipalityRepository(context),
            new PickupPointRepository(context),
            NullLogger<ReferenceDataSeeder>.Instance);
        await seeder.LoadAsync(includeDevelopmentOnly: false, CancellationToken);
        context.ChangeTracker.Clear();
        return context;
    }

    private static ComgasDbContext Context(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        return new ComgasDbContext(options.Options);
    }
}
