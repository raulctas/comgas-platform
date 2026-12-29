using AutoFixture;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Commands.PlaceOrder;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Common;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestPlaceOrderCommandHandler : CommandHandlerTesterBase<PlaceOrderCommandHandler>
{
    private readonly Product _cylinder = Product.Create("cilindro-nuevo-10kg", new("Cilindro", "Cilindro", string.Empty, string.Empty), ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
    private readonly Contract _contract = Contract.Create(
        ContractNumber.Create(2027, 101),
        new ContractDetails("María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Guid.CreateVersion7(), "Calle 1", "es"),
        true,
        "2026-12",
        DateTime.UtcNow,
        Guid.CreateVersion7());

    private readonly PickupPoint _point;
    private readonly Contact _contact;
    private bool _hasContract = true;
    private readonly User _customer = User.RegisterCustomer("lucia@example.com", "Lucía", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);

    public TestPlaceOrderCommandHandler()
    {
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        _point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [_cylinder.Id], 1, true));
        Fixture.Inject(Options.Create(new ContractOptions()));
        Fixture.Inject(new OrderDetailMapper(GetMock<ICatalogReadRepository>().Object, GetMock<IPaymentRepository>().Object, new PaymentAvailability(GetMock<IPaymentGateway>().Object, GetMock<IUserRepository>().Object, GetMock<IUserContextProvider>().Object)));
        GetMock<IOrderRepository>();
        _customer.MarkEmailConfirmed();
        _contract.AssignTo(_customer.Id);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(_customer.Id);
        GetMock<IUserRepository>().Setup(repository => repository.GetById(_customer.Id, CancellationToken)).ReturnsAsync(_customer);
        GetMock<IContractRepository>().Setup(repository => repository.FindByOwner(_customer.Id, CancellationToken)).ReturnsAsync(() => _hasContract ? _contract : null);
        GetMock<IContractRepository>().Setup(repository => repository.GetById(_contract.Id, CancellationToken)).ReturnsAsync(_contract);
        _contact = new Contact(_customer.Id, "Pedro Gómez", new NationalId("90010154321"), new PhoneNumber("+5359999999"));
        GetMock<IContactRepository>().Setup(repository => repository.FindById(_contact.Id, CancellationToken)).ReturnsAsync(_contact);
        var sequence = new Mock<IContractNumberSequence>();
        sequence.Setup(numbers => numbers.Next(It.IsAny<int>(), CancellationToken)).ReturnsAsync(42);
        Fixture.Inject(new ContractNumberGenerator(sequence.Object));
        GetMock<IPickupPointRepository>().Setup(repository => repository.FindById(_point.Id, CancellationToken)).ReturnsAsync(_point);
        GetMock<IProductRepository>().Setup(repository => repository.FindById(_cylinder.Id, CancellationToken)).ReturnsAsync(_cylinder);
        GetMock<ICylinderRepository>().Setup(repository => repository.CountHeldBy(_contract.Id, CancellationToken)).ReturnsAsync(0);
    }

    [TestMethod]
    public async Task HandleInsertsOrderAndCommits()
    {
        Order? inserted = null;
        GetMock<IOrderRepository>().Setup(repository => repository.Insert(It.IsAny<Order>())).Callback<Order>(order => inserted = order);

        var placed = await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(inserted!.ReservationCode.Value, placed.ReservationCode);
        Assert.IsTrue(inserted.AcceptsAccessToken(placed.AccessToken));
        Assert.AreEqual(210m, placed.Total.Amount);
        Assert.AreEqual(_point.Id, _contract.PreferredPickupPointId);
        Assert.AreEqual(_customer.Id, inserted.CustomerUserId);
        Assert.AreEqual(_contact.Id, _contract.PreferredContactId);
        Assert.AreEqual(_contract.Id, inserted.ContractId);
        Assert.AreEqual(new OrderPickupPersonDto(_contact.Id, "Pedro Gómez", "*******4321", "+5359999999"), placed.Order.PickupPerson);
        GetMock<IContractRepository>().Verify(repository => repository.Insert(It.IsAny<Contract>()), Times.Never);
        VerifyCommitted();
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("otra@example.com", false)]
    [DataRow(" Lucia@Example.com ", true)]
    public async Task OnlyTheOrdersOfTheTestAccountAreMarked(string? testAccount, bool expected)
    {
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.TestAccountEmail).Returns(testAccount);
        Order? inserted = null;
        GetMock<IOrderRepository>().Setup(repository => repository.Insert(It.IsAny<Order>())).Callback<Order>(order => inserted = order);

        await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(expected, inserted!.IsTest);
        Assert.IsTrue(inserted.HoldsQuota, "Todos descuentan cupo.");
    }

    [TestMethod]
    public async Task TheMessengerIsAnotherContactOfTheAccount()
    {
        var messenger = new Contact(_customer.Id, "Luis Mensajero", new NationalId("88020254321"), new PhoneNumber("+5358888888"));
        var foreign = new Contact(Guid.CreateVersion7(), "De otra cuenta", new NationalId("87020254321"), new PhoneNumber("+5357777777"));
        GetMock<IContactRepository>().Setup(repository => repository.FindById(messenger.Id, CancellationToken)).ReturnsAsync(messenger);
        GetMock<IContactRepository>().Setup(repository => repository.FindById(foreign.Id, CancellationToken)).ReturnsAsync(foreign);

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command() with { MessengerContactId = foreign.Id }, CancellationToken));
        VerifyNotCommitted();
        var placed = await Sut.Handle(Command() with { MessengerContactId = messenger.Id }, CancellationToken);

        Assert.AreEqual("Pedro Gómez", placed.Order.PickupPerson.FullName);
        Assert.AreEqual(new OrderPickupPersonDto(messenger.Id, "Luis Mensajero", "*******4321", "+5358888888"), placed.Order.Messenger);
        Assert.AreEqual(_contact.Id, _contract.PreferredContactId);
    }

    [TestMethod]
    [DataRow("+53 5 123 4567", "+5351234567")]
    [DataRow("612 345 678", null)]
    public async Task TheFirstPurchaseCreatesTheContractWithTheDataOfTheAccount(string accountPhone, string? contractPhone)
    {
        _hasContract = false;
        _customer.UpdateProfile("Lucía", accountPhone, "ES", "en");
        Contract? created = null;
        GetMock<IContractRepository>().Setup(repository => repository.Insert(It.IsAny<Contract>())).Callback<Contract>(contract => created = contract);

        var placed = await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(created!.Number.Value, placed.Order.Contract.ContractNumber);
        Assert.AreEqual(_customer.Id, created.OwnerUserId);
        Assert.AreEqual(("Lucía", "lucia@example.com", "en"), (created.HolderFullName, created.Email, created.LanguageCode));
        Assert.AreEqual(contractPhone, created.Phone?.Value);
        Assert.IsNull(created.NationalId);
        VerifyCommitted();
    }

    [TestMethod]
    public async Task HandleRequiresAConfirmedEmailAndAContactOfTheAccount()
    {
        var other = User.RegisterCustomer("otro@example.com", "Otro", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);
        GetMock<IUserRepository>().Setup(repository => repository.GetById(other.Id, CancellationToken)).ReturnsAsync(other);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(other.Id);

        var unconfirmed = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command(), CancellationToken));
        other.MarkEmailConfirmed();
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command(), CancellationToken));

        Assert.AreEqual(ComgasErrors.EmailNotConfirmed, unconfirmed.ErrorType);
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleReturnsSameOrderWhenIdempotencyKeyRepeats()
    {
        var command = Command();
        var (existing, _) = Order.Place(ReservationCode.Generate(), _contract, _point, PickupPerson.From(_contact), [(_cylinder, 1)], 0, new PayerDetails("Ana", "ana@example.com", null, "ES"), "es", "v", command.IdempotencyKey, _customer.Id);
        GetMock<IOrderRepository>().Setup(repository => repository.FindByIdempotencyKey(command.IdempotencyKey, CancellationToken)).ReturnsAsync(existing);

        var placed = await Sut.Handle(command, CancellationToken);

        Assert.AreEqual(existing.ReservationCode.Value, placed.ReservationCode);
        Assert.AreEqual(string.Empty, placed.AccessToken);
        VerifyNotCommitted();

        // La clave de otro cliente no enseña su pedido.
        OrderEmailSamples.Set(existing, nameof(Order.CustomerUserId), Guid.CreateVersion7());
        Assert.AreNotEqual(existing.ReservationCode.Value, (await Sut.Handle(command, CancellationToken)).ReservationCode);
        OrderEmailSamples.Set(existing, nameof(Order.CustomerUserId), null!);
        Assert.AreNotEqual(existing.ReservationCode.Value, (await Sut.Handle(command, CancellationToken)).ReservationCode);
    }

    [TestMethod]
    public async Task HandleThrowsWhenThePointIsNotFound()
    {
        var point = await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command() with { PickupPointId = Guid.CreateVersion7() }, CancellationToken));

        Assert.AreEqual(ComgasErrors.PickupPointNotFound, point.ErrorType);
    }

    [TestMethod]
    public async Task HandleThrowsWhenAProductDoesNotExist()
    {
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command() with { Lines = [new OrderLineInput { ProductId = Guid.CreateVersion7(), ItemsQuantity = 1 }] }, CancellationToken));

        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleTriesAnotherReservationCodeWhenItIsTaken()
    {
        var tried = new List<ReservationCode>();
        GetMock<IOrderRepository>().Setup(repository => repository.ReservationCodeExists(Capture.In(tried), CancellationToken)).ReturnsAsync(() => tried.Count == 1);

        var placed = await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(2, tried.Count);
        Assert.AreEqual(tried[1].Value, placed.ReservationCode);
    }

    [TestMethod]
    public void CommandNeedsTermsIdempotencyKeyAndOneLinePerProduct()
    {
        var context = new System.ComponentModel.DataAnnotations.ValidationContext(new object());
        var command = Command();

        var errors = (command with { AcceptsTerms = false, IdempotencyKey = Guid.Empty, MessengerContactId = command.ContactId, Lines = [command.Lines[0], command.Lines[0]] }).Validate(context).ToList();

        CollectionAssert.AreEqual(new[] { "AcceptsTerms", "IdempotencyKey", "MessengerContactId", "Lines" }, errors.SelectMany(error => error.MemberNames).ToArray());
        Assert.AreEqual(0, command.Validate(context).Count());
    }

    [TestMethod]
    public async Task HandleThrowsWhenLinesExceedLimits()
    {
        var exception = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command() with { Lines = [new OrderLineInput { ProductId = _cylinder.Id, ItemsQuantity = 3 }] }, CancellationToken));

        Assert.AreEqual(ComgasErrors.CylinderLimitExceeded, exception.ErrorType);
        VerifyNotCommitted();
    }

    private PlaceOrderCommand Command() => new()
    {
        ContactId = _contact.Id,
        PickupPointId = _point.Id,
        Lines = [new OrderLineInput { ProductId = _cylinder.Id, ItemsQuantity = 2 }],
        Payer = new PayerInput { FullName = "Ana Payer", Email = "ana@example.com", CountryId = "ES" },
        LanguageCode = "es",
        AcceptsTerms = true,
        IdempotencyKey = Guid.CreateVersion7(),
    };
}
