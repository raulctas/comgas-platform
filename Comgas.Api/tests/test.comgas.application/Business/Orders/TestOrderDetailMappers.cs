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
        var order = PlacedOrder(null);
        GetMock<ICatalogReadRepository>();
        OrderEmailSamples.Set(order, nameof(Order.ProtectedPickupCode), "cifrado");
        MoveTo(order, status);

        var withoutLocation = await Sut.Map(order, contract, CancellationToken);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindMunicipalityLocation(ContractSamples.Municipality, CancellationToken)).ReturnsAsync(ContractSamples.Location);
        var detail = await Sut.Map(order, contract, CancellationToken);

        Assert.AreEqual(hasPickupCode, detail.HasPickupCode);
        Assert.AreEqual(status == OrderStatus.Placed ? order.CreatedAt.AddHours(24) : null, detail.PaymentDueAt);
        Assert.AreEqual("Cruces", detail.Contract.MunicipalityName);
        Assert.AreEqual("Cienfuegos", detail.Contract.ProvinceName);
        Assert.AreEqual(string.Empty, withoutLocation.Contract.MunicipalityName);
        Assert.AreEqual(string.Empty, withoutLocation.Contract.ProvinceName);
    }

    [TestMethod]
    public async Task TheTeamSeesWhoCollectsItWithTheFullData()
    {
        var users = Mock.Of<IUserRepository>(repository =>
            repository.GetByIds(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken) == Task.FromResult<IReadOnlyList<User>>(new List<User>()));
        var mapper = new ManagedOrderDetailMapper(Sut, users, GetMock<ICylinderRepository>().Object, GetMock<IDateTimeProvider>().Object);
        var contract = ContractSamples.Family();

        var holder = await mapper.Map(PlacedOrder(null), contract, CancellationToken);
        var other = await mapper.Map(PlacedOrder(("Pedro Gómez", "90010154321")), contract, CancellationToken);

        Assert.AreEqual(new ManagedOrderPickupPersonDto("María Pérez García", "85010112345", true), holder.FullPickupPerson);
        Assert.AreEqual(new ManagedOrderPickupPersonDto("Pedro Gómez", "90010154321", false), other.FullPickupPerson);
    }

    private static Order PlacedOrder((string FullName, string NationalId)? pickup)
    {
        var product = Product.Create("cilindro-nuevo-10kg", "Cilindro", ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
        var municipality = new Municipality(ContractSamples.Municipality, ContractSamples.Province, "Cruces");
        municipality.Activate();
        var point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [product.Id], 1, true));
        var (order, _) = Order.Place(ReservationCode.Generate(), ContractSamples.Family(), point, [(product, 1)], 0, new PayerDetails("Ana", "ana@example.com", null, "ES"), "es", "v", Guid.CreateVersion7(), null, pickup);
        return order;
    }

    private static void MoveTo(Order order, OrderStatus status) => typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(order, status);
}
