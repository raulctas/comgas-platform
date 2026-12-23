using AutoFixture;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Commands.CreateContract;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Application.Tests.Business.Contracts;

[TestClass]
public sealed class TestCreateContractCommandHandler : CommandHandlerTesterBase<CreateContractCommandHandler>
{
    private readonly Municipality _cruces = new(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");

    private readonly Guid _customer = Guid.CreateVersion7();

    public TestCreateContractCommandHandler()
    {
        GetMock<IUserContextProvider>().Setup(user => user.GetRequiredUserId()).Returns(_customer);
        _cruces.Activate();
        Fixture.Inject(Options.Create(new ContractOptions { TermsVersion = "2026-12" }));
        GetMock<IContractRepository>();
        GetMock<IMunicipalityRepository>().Setup(repository => repository.GetById(_cruces.Id, CancellationToken)).ReturnsAsync(_cruces);
        GetMock<IContractNumberSequence>().Setup(sequence => sequence.Next(2026, CancellationToken)).ReturnsAsync(15);
        GetMock<ICatalogReadRepository>()
            .Setup(catalog => catalog.FindMunicipalityLocation(_cruces.Id, CancellationToken))
            .ReturnsAsync(new MunicipalityLocationDto(_cruces.Id, "Cruces", Guid.CreateVersion7(), "Cienfuegos"));
    }

    [TestMethod]
    public async Task HandleCreatesActiveContractWithNumber()
    {
        Contract? inserted = null;
        GetMock<IContractRepository>().Setup(repository => repository.Insert(It.IsAny<Contract>())).Callback<Contract>(contract => inserted = contract);

        var created = await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(new ContractCreatedDto("CG-2026-000015-1", "M. Pérez G.", "Cruces", inserted!.CreatedAt), created);
        Assert.AreEqual(ContractStatus.Active, inserted.Status);
        Assert.AreEqual(_customer, inserted.OwnerUserId, "Queda en la cuenta de quien contrata.");
        Assert.AreEqual("+5351234567", inserted.Phone.Value);
        Assert.AreEqual("2026-12", inserted.TermsVersion);
        Assert.AreEqual(Now, inserted.TermsAcceptedAt);
        Assert.IsInstanceOfType<CreatedContractDomainEvent>(inserted.DomainEvents.Single());
        VerifyCommitted();
    }

    [TestMethod]
    public async Task HandleReturnsSameContractWhenIdempotencyKeyRepeats()
    {
        var command = Command();
        var existing = Contract.Create(ContractNumber.Create(2026, 3), Details(), true, "2026-12", Now, command.IdempotencyKey);
        GetMock<IContractRepository>().Setup(repository => repository.FindByIdempotencyKey(command.IdempotencyKey, CancellationToken)).ReturnsAsync(existing);

        var created = await Sut.Handle(command, CancellationToken);

        Assert.AreEqual(existing.Number.Value, created.ContractNumber);
        GetMock<IContractRepository>().Verify(repository => repository.Insert(It.IsAny<Contract>()), Times.Never());
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleDoesNothingWhenHoneypotFilled()
    {
        var created = await Sut.Handle(Command() with { Website = "https://spam.example" }, CancellationToken);

        Assert.AreEqual("CG-2026-999999-9", created.ContractNumber);
        Assert.AreEqual("M. Pérez G.", created.HolderMaskedName);
        GetMock<IContractRepository>().Verify(repository => repository.Insert(It.IsAny<Contract>()), Times.Never());
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleThrowsWhenMunicipalityWithoutCoverage()
    {
        _cruces.Deactivate();

        var exception = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command(), CancellationToken));

        Assert.AreEqual(ComgasErrors.MunicipalityNotActive, exception.ErrorType);
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleTurnsBadPhonesAndNationalIdsIntoBusinessErrors()
    {
        var phone = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command() with { Phone = "51234567" }, CancellationToken));
        var nationalId = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command() with { NationalId = "85010112A45" }, CancellationToken));

        Assert.AreEqual(ComgasErrors.InvalidPhoneNumber, phone.ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidNationalId, nationalId.ErrorType);
    }

    [TestMethod]
    public async Task HandleNeedsBothAcceptances()
    {
        var exception = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command() with { AcceptsPrivacy = false }, CancellationToken));

        var withoutTerms = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(Command() with { AcceptsTerms = false }, CancellationToken));

        Assert.AreEqual(ComgasErrors.TermsNotAccepted, exception.ErrorType);
        Assert.AreEqual(ComgasErrors.TermsNotAccepted, withoutTerms.ErrorType);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    [TestMethod]
    public async Task HandleLeavesTheMunicipalityNameEmptyWhenItIsGone()
    {
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindMunicipalityLocation(_cruces.Id, CancellationToken)).ReturnsAsync((MunicipalityLocationDto?)null);

        var created = await Sut.Handle(Command(), CancellationToken);

        Assert.AreEqual(string.Empty, created.MunicipalityName);
    }

    [TestMethod]
    public void CommandNeedsMunicipalityAndIdempotencyKey()
    {
        var context = new System.ComponentModel.DataAnnotations.ValidationContext(new object());

        var errors = (Command() with { MunicipalityId = Guid.Empty, IdempotencyKey = Guid.Empty }).Validate(context).ToList();

        CollectionAssert.AreEqual(new[] { "MunicipalityId", "IdempotencyKey" }, errors.SelectMany(error => error.MemberNames).ToArray());
        Assert.AreEqual(0, Command().Validate(context).Count());
    }

    private CreateContractCommand Command() => new()
    {
        Segment = CustomerSegment.Family,
        HolderFullName = "María Pérez García",
        NationalId = "85010112345",
        Phone = "+53 5 123 4567",
        Email = "maria@example.com",
        MunicipalityId = _cruces.Id,
        Address = "Calle 1 # 23",
        LanguageCode = "es",
        AcceptsTerms = true,
        AcceptsPrivacy = true,
        IdempotencyKey = Guid.Parse("0193e2c0-1111-7000-8000-000000000001"),
    };

    private ContractDetails Details() =>
        new(CustomerSegment.Family, null, null, null, "María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", _cruces.Id, "Calle 1", "es");
}
