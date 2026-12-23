using System.Text.Json;
using AutoFixture;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Events;
using Comgas.Application.Business.Contracts.Queries;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contracts;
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
public sealed class TestGetContractPurchaseOptionsQueryHandler : QueryHandlerTesterBase<GetContractPurchaseOptionsQueryHandler>
{
    private static readonly ProductDto Cylinder = new(Guid.CreateVersion7(), "cilindro-nuevo-10kg", ProductType.NewCylinderWithGas, 10, new MoneyDto(105, "USD"));
    private static readonly ProductDto Refill = new(Guid.CreateVersion7(), "recarga-10kg", ProductType.Refill, 10, new MoneyDto(39, "USD"));
    private static readonly ProductDto Module = new(Guid.CreateVersion7(), "modulo-instalacion", ProductType.InstallationModule, null, new MoneyDto(20, "USD"));

    [TestMethod]
    public async Task HandleReturnsMaskedNameAndAllowedProducts()
    {
        var contract = ContractSamples.Family();
        var point = Guid.CreateVersion7();
        contract.PreferPickupPoint(point);
        Found(contract);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindMunicipalityLocation(ContractSamples.Municipality, CancellationToken)).ReturnsAsync(ContractSamples.Location);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.SuggestPickupPoint(ContractSamples.Municipality, point, CancellationToken)).ReturnsAsync(point);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.GetActiveProducts(CancellationToken)).ReturnsAsync([Cylinder, Refill, Module]);

        var options = await Sut.Handle(new GetContractPurchaseOptionsQuery(" cg-2027-000101-7 "), CancellationToken);

        Assert.AreEqual("CG-2027-000101-7", options.ContractNumber);
        Assert.AreEqual("M. Pérez G.", options.HolderMaskedName);
        Assert.AreEqual(CustomerSegment.Family, options.Segment);
        Assert.AreEqual("Cruces", options.MunicipalityName);
        Assert.AreEqual(ContractSamples.Municipality, options.MunicipalityId);
        Assert.AreEqual("Cienfuegos", options.ProvinceName);
        Assert.AreEqual(ContractSamples.Province, options.ProvinceId);
        Assert.AreEqual(point, options.SuggestedPickupPointId);
        Assert.AreEqual(0, options.HeldCylindersQuantity);
        CollectionAssert.AreEqual(new[] { 2, 0, 10 }, options.Options.Select(option => option.MaxItemsQuantity).ToArray());
        Assert.AreEqual(Refill.Price, options.Options[1].Price);
        var json = JsonSerializer.Serialize(options);
        Assert.IsFalse(json.Contains("85010112345", StringComparison.Ordinal) || json.Contains("5351234567", StringComparison.Ordinal) || json.Contains("maria@", StringComparison.Ordinal) || json.Contains("Calle", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("CG-2027-000999-0")]
    [DataRow("CG-2027-000101-4")]
    [DataRow("no")]
    public async Task HandleThrowsWhenContractNotFoundOrCheckDigitWrong(string number)
    {
        GetMock<IContractRepository>();

        var exception = await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new GetContractPurchaseOptionsQuery(number), CancellationToken));

        Assert.AreEqual(ComgasErrors.ContractNotFound, exception.ErrorType);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public async Task HandleThrowsConflictWhenNotActive()
    {
        var contract = ContractSamples.Family();
        contract.ChangeStatus(ContractStatus.Suspended);
        Found(contract);

        var exception = await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(new GetContractPurchaseOptionsQuery(contract.Number.Value), CancellationToken));

        Assert.AreEqual(ComgasErrors.ContractNotActive, exception.ErrorType);
    }

    [TestMethod]
    public async Task HandleThrowsWhenTheMunicipalityIsGone()
    {
        Found(ContractSamples.Family());
        GetMock<ICatalogReadRepository>();

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new GetContractPurchaseOptionsQuery("CG-2027-000101-7"), CancellationToken));
    }

    [TestMethod]
    public async Task HandleTreatsAContractOfAnotherAccountAsUnknown()
    {
        var contract = ContractSamples.Family();
        Found(contract);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(Guid.CreateVersion7());

        var exception = await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new GetContractPurchaseOptionsQuery(contract.Number.Value), CancellationToken));

        Assert.AreEqual(ComgasErrors.ContractNotFound, exception.ErrorType);
    }

    /// <summary>El contrato existe y es de la cuenta del cliente que pregunta.</summary>
    private void Found(Contract contract)
    {
        var owner = Guid.CreateVersion7();
        contract.AssignTo(owner);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(owner);
        GetMock<IContractRepository>().Setup(repository => repository.FindByNumber(contract.Number, CancellationToken)).ReturnsAsync(contract);
    }
}

[TestClass]
public sealed class TestQueueContractCreatedEmailWhenCreatedContractDomainEventHandler
    : ComgasTesterBase<QueueContractCreatedEmailWhenCreatedContractDomainEventHandler>
{
    [TestMethod]
    public async Task HandleQueuesContractCreatedEmail()
    {
        var contract = ContractSamples.Family();
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);
        OutboxEmail? queued = null;
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(email => queued = email);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        Assert.AreEqual("maria@example.com", queued!.RecipientEmail);
        Assert.AreEqual(EmailTemplateCode.ContractCreated, queued.TemplateCode);
        Assert.AreEqual("en", queued.LanguageCode);
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(queued.TemplateData)!;
        Assert.AreEqual("María Pérez García", data["holderName"]);
        Assert.AreEqual("CG-2027-000101-7", data["contractNumber"]);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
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
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindMunicipalityLocation(ContractSamples.Municipality, CancellationToken)).ReturnsAsync(ContractSamples.Location);

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        CollectionAssert.AreEqual(new[] { "comercial@surl.example", "jefe@surl.example" }, _queued.Select(email => email.RecipientEmail).ToArray());
        Assert.IsTrue(_queued.All(email => email.TemplateCode == EmailTemplateCode.CommercialContractCreated && email.LanguageCode == "es"));
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!;
        Assert.AreEqual("Negocio", data["segment"]);
        Assert.AreEqual("Hostal Sol (Luis Díaz)", data["holderOrBusiness"]);
        Assert.AreEqual("70010112345 / NIT NIT-1", data["nationalIdOrTaxId"]);
        Assert.AreEqual("Cruces, Cienfuegos", data["municipality"]);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public async Task HandleShowsOnlyTheNationalIdOfABusinessWithoutTaxId()
    {
        var contract = ContractSamples.Business(taxId: null);
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);
        GetMock<ICatalogReadRepository>();

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        Assert.AreEqual("70010112345", JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!["nationalIdOrTaxId"]);
    }

    [TestMethod]
    public async Task HandleDescribesAFamilyWithoutTaxId()
    {
        var contract = ContractSamples.Family();
        GetMock<IContractRepository>().Setup(repository => repository.GetById(contract.Id, CancellationToken)).ReturnsAsync(contract);
        GetMock<ICatalogReadRepository>();

        await Sut.Handle(new CreatedContractDomainEvent(contract.Id, Now), CancellationToken);

        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(_queued[0].TemplateData)!;
        Assert.AreEqual("Familia", data["segment"]);
        Assert.AreEqual("María Pérez García", data["holderOrBusiness"]);
        Assert.AreEqual("85010112345", data["nationalIdOrTaxId"]);
        Assert.AreEqual(string.Empty, data["municipality"]);
    }
}

[TestClass]
public sealed class TestLinkAccountContractCommandHandler : CommandHandlerTesterBase<LinkAccountContractCommandHandler>
{
    [TestMethod]
    public async Task HandleNeedsTheMunicipalityOfTheContract()
    {
        var located = ContractSamples.Family();
        var lost = ContractSamples.Family(103);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(Guid.CreateVersion7());
        GetMock<IContractRepository>().Setup(contracts => contracts.FindByNumber(located.Number, CancellationToken)).ReturnsAsync(located);
        GetMock<IContractRepository>().Setup(contracts => contracts.FindByNumber(lost.Number, CancellationToken)).ReturnsAsync(lost);
        var catalog = GetMock<ICatalogReadRepository>();
        catalog.Setup(repository => repository.FindMunicipalityLocation(ContractSamples.Municipality, CancellationToken)).ReturnsAsync(ContractSamples.Location);

        var linked = await Sut.Handle(Command(located), CancellationToken);
        catalog.Setup(repository => repository.FindMunicipalityLocation(ContractSamples.Municipality, CancellationToken)).ReturnsAsync((MunicipalityLocationDto?)null);

        Assert.AreEqual("Cruces", linked.MunicipalityName);
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command(lost), CancellationToken));
    }

    private static LinkAccountContractCommand Command(Contract contract) => new() { ContractNumber = contract.Number.Value, NationalId = "85010112345" };
}
