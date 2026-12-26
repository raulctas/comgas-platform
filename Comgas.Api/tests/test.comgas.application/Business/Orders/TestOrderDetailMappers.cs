using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Management;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Common;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

/// <summary>El detalle de un pedido, para quien lo paga y para el equipo.</summary>
[TestClass]
public sealed class TestOrderDetailMappers : ComgasTesterBase<OrderDetailMapper>
{
    [TestMethod]
    [DataRow(OrderStatus.Placed, false)]
    [DataRow(OrderStatus.Paid, true)]
    [DataRow(OrderStatus.InWarehouse, true)]
    [DataRow(OrderStatus.ReadyForPickup, true)]
    [DataRow(OrderStatus.Incident, true)]
    public async Task TheDetailSaysWhereItIsAndWhetherItHasAPickupCode(OrderStatus status, bool hasPickupCode)
    {
        var contract = ContractSamples.Family();
        var order = PlacedOrder();
        GetMock<ICatalogReadRepository>();
        OrderEmailSamples.Set(order, nameof(Order.ProtectedPickupCode), "cifrado");
        MoveTo(order, status);

        var detail = await Sut.Map(order, contract, CancellationToken);

        Assert.AreEqual(hasPickupCode, detail.HasPickupCode);
        Assert.AreEqual(status == OrderStatus.Placed ? order.CreatedAt.AddHours(24) : null, detail.PaymentDueAt);
    }

    [TestMethod]
    public async Task TheTeamSeesWhoCollectsItWithTheFullData()
    {
        var users = Mock.Of<IUserRepository>(repository =>
            repository.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken) == Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>()));
        var mapper = new ManagedOrderDetailMapper(Sut, users, GetMock<ICylinderRepository>().Object, GetMock<IDateTimeProvider>().Object);

        var detail = await mapper.Map(PlacedOrder(), ContractSamples.Family(), CancellationToken);

        Assert.AreEqual(new ManagedOrderPickupPersonDto("Pedro Gómez", "90010154321", "+5359999999"), detail.FullPickupPerson);
        Assert.AreEqual(new OrderPickupPersonDto(null, "Pedro Gómez", "*******4321", "+5359999999"), detail.PickupPerson);
        Assert.IsNull(detail.Messenger);
        Assert.IsNull(detail.FullMessenger);

        var sent = await mapper.Map(PlacedOrder(new PickupPerson(null, "Luis Mensajero", "88020254321", "+5358888888")), ContractSamples.Family(), CancellationToken);
        Assert.AreEqual("Pedro Gómez", sent.FullPickupPerson.FullName);
        Assert.AreEqual(new ManagedOrderPickupPersonDto("Luis Mensajero", "88020254321", "+5358888888"), sent.FullMessenger);
        Assert.AreEqual(new OrderPickupPersonDto(null, "Luis Mensajero", "*******4321", "+5358888888"), sent.Messenger);
    }

    private static Order PlacedOrder(PickupPerson? messenger = null)
    {
        var product = Product.Create("cilindro-nuevo-10kg", new("Cilindro", "Cilindro", string.Empty, string.Empty), ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
        var municipality = new Municipality(ContractSamples.Municipality, ContractSamples.Province, "Cruces");
        municipality.Activate();
        var point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [product.Id], 1, true));
        var (order, _) = Order.Place(ReservationCode.Generate(), ContractSamples.Family(), point, new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), [(product, 1)], 0, new PayerDetails("Ana", "ana@example.com", null, "ES"), "es", "v", Guid.CreateVersion7(), null, messenger);
        return order;
    }

    private static void MoveTo(Order order, OrderStatus status) => typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(order, status);
}
