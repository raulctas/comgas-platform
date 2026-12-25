using System.Text.Json;
using AutoFixture;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Events;
using Comgas.Application.Business.Contracts.Queries;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Products;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Application.Tests.Business.Contracts;

internal static class ContractSamples
{
    public static readonly Guid Municipality = Guid.CreateVersion7();
    public static readonly Guid Province = Guid.CreateVersion7();

    public static Contract Family(int sequence = 101) =>
        Contract.Create(
            ContractNumber.Create(2027, sequence),
            new ContractDetails(CustomerSegment.Family, null, null, null, "María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Municipality, "Calle 1", "en"),
            true,
            "2026-12",
            new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc),
            Guid.CreateVersion7());

    public static Contract Business(string? taxId = "NIT-1") =>
        Contract.Create(
            ContractNumber.Create(2027, 102),
            new ContractDetails(CustomerSegment.Business, BusinessType.Hostel, "Hostal Sol", taxId, "Luis Díaz", new NationalId("70010112345"), new PhoneNumber("+5352222222"), "hostal@example.com", Municipality, "Calle 2", "es"),
            true,
            "2026-12",
            new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc),
            Guid.CreateVersion7());

    public static MunicipalityLocationDto Location => new(Municipality, "Cruces", Province, "Cienfuegos");
}

[TestClass]
public sealed class TestGetPurchaseOptionsQueryHandler : QueryHandlerTesterBase<GetPurchaseOptionsQueryHandler>
{
    private static readonly ProductDto Cylinder = new(Guid.CreateVersion7(), "cilindro-nuevo-10kg", ProductType.NewCylinderWithGas, 10, new MoneyDto(105, "USD"));
    private static readonly ProductDto Refill = new(Guid.CreateVersion7(), "recarga-10kg", ProductType.Refill, 10, new MoneyDto(39, "USD"));
    private static readonly ProductDto Module = new(Guid.CreateVersion7(), "modulo-instalacion", ProductType.InstallationModule, null, new MoneyDto(20, "USD"));
    private readonly Guid _user = Guid.CreateVersion7();

    public TestGetPurchaseOptionsQueryHandler()
    {
        GetMock<IUserContextProvider>().SetupGet(users => users.UserId).Returns(_user);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetActiveProducts(CancellationToken)).ReturnsAsync([Cylinder, Refill, Module]);
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(true);
        GetMock<IContractRepository>();
    }

    [TestMethod]
    [DataRow(false, CustomerSegment.Family, 2)]
    [DataRow(true, CustomerSegment.Business, 10)]
    public async Task BeforeTheFirstPurchaseTheCustomerChoosesTheSegment(bool isBusiness, CustomerSegment segment, int maxCylinders)
    {
        var options = await Sut.Handle(new GetPurchaseOptionsQuery(isBusiness), CancellationToken);

        Assert.AreEqual(segment, options.Segment);
        Assert.IsFalse(options.HasContract);
        Assert.IsNull(options.SuggestedPickupPointId);
        Assert.IsNull(options.SuggestedContactId);
        Assert.IsTrue(options.IsPaymentAvailable);
        CollectionAssert.AreEqual(new[] { maxCylinders, 0, 10 }, options.Options.Select(option => option.MaxItemsQuantity).ToArray());
        Assert.AreEqual(Refill.Price, options.Options[1].Price);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public async Task WithoutASessionTheyAreThoseOfAFirstPurchase()
    {
        GetMock<IUserContextProvider>().SetupGet(users => users.UserId).Returns((Guid?)null);

        var options = await Sut.Handle(new GetPurchaseOptionsQuery(false), CancellationToken);

        Assert.IsFalse(options.HasContract);
        CollectionAssert.AreEqual(new[] { 2, 0, 10 }, options.Options.Select(option => option.MaxItemsQuantity).ToArray());
        GetMock<IContractRepository>().Verify(contracts => contracts.FindByOwner(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AfterwardsTheContractDecidesAndProposesTheLastPointAndContact()
    {
        var contract = ContractSamples.Family();
        var (point, contact) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        contract.Prefer(point, contact);
        Owns(contract);
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.CountHeldBy(contract.Id, CancellationToken)).ReturnsAsync(1);

        var options = await Sut.Handle(new GetPurchaseOptionsQuery(true), CancellationToken);

        Assert.AreEqual((CustomerSegment.Family, true, point, contact, 1), (options.Segment, options.HasContract, options.SuggestedPickupPointId, options.SuggestedContactId, options.HeldCylindersQuantity));
        CollectionAssert.AreEqual(new[] { 1, 1, 10 }, options.Options.Select(option => option.MaxItemsQuantity).ToArray());
    }

    [TestMethod]
    public async Task ASuspendedContractCannotBuy()
    {
        var contract = ContractSamples.Family();
        contract.ChangeStatus(ContractStatus.Suspended);
        Owns(contract);

        var exception = await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(new GetPurchaseOptionsQuery(false), CancellationToken));

        Assert.AreEqual(ComgasErrors.ContractNotActive, exception.ErrorType);
    }

    private void Owns(Contract contract) =>
        GetMock<IContractRepository>().Setup(contracts => contracts.FindByOwner(_user, CancellationToken)).ReturnsAsync(contract);
}

[TestClass]
public sealed class TestQueueCommercialContractCopyWhenCreatedContractDomainEventHandler
    : ComgasTesterBase<QueueCommercialContractCopyWhenCreatedContractDomainEventHandler>
{
    private readonly List<OutboxEmail> _queued = [];

    public TestQueueCommercialContractCopyWhenCreatedContractDomainEventHandler()
    {
        Fixture.Inject(Options.Create(new CommercialNotificationOptions { CommercialAddresses = ["comercial@surl.example", "jefe@surl.example"] }));
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(_queued.Add);
    }

    [TestMethod]
    public async Task HandleQueuesOneCopyPerCommercialAddress()
    {
        var contract = ContractSamples.Business();
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        CollectionAssert.AreEqual(new[] { "comercial@surl.example", "jefe@surl.example" }, _queued.Select(email => email.RecipientEmail).ToArray());
        Assert.IsTrue(_queued.All(email => email.TemplateCode == EmailTemplateCode.CommercialContractCreated && email.LanguageCode == "es"));
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!;
        Assert.AreEqual("Negocio", data["segment"]);
        Assert.AreEqual("Hostal Sol (Luis Díaz)", data["holderOrBusiness"]);
        Assert.AreEqual("NIT-1", data["nationalIdOrTaxId"]);
        Assert.AreEqual("+5352222222", data["phone"]);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public async Task HandleShowsOnlyTheNationalIdOfABusinessWithoutTaxId()
    {
        var contract = ContractSamples.Business(taxId: null);
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        Assert.AreEqual("70010112345", JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!["nationalIdOrTaxId"]);
    }

    [TestMethod]
    public async Task HandleLeavesEmptyWhatTheCustomerHasNotGiven()
    {
        var details = new ContractDetails(CustomerSegment.Family, null, null, null, "Lucía Rodríguez", null, null, "lucia@example.com", null, null, "es");
        var contract = Contract.Create(ContractNumber.Create(2027, 5), details, true, "v", Now, Guid.CreateVersion7());
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!;
        Assert.AreEqual((string.Empty, string.Empty), (data["nationalIdOrTaxId"], data["phone"]));
    }

    [TestMethod]
    public async Task HandleDescribesAFamily()
    {
        var contract = ContractSamples.Family();
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!;
        Assert.AreEqual("Familia", data["segment"]);
        Assert.AreEqual("María Pérez García", data["holderOrBusiness"]);
        Assert.AreEqual("85010112345", data["nationalIdOrTaxId"]);
    }
}
