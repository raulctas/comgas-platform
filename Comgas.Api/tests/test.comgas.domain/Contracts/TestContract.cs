using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Contracts;
using Comgas.Domain.Products;

namespace Comgas.Domain.Tests.Contracts;

[TestClass]
public sealed class TestContract
{
    private static readonly DateTime Now = new(2027, 1, 10, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Municipality = Guid.CreateVersion7();

    [TestMethod]
    public void ContractNumbersCarryALuhnCheckDigit()
    {
        var number = ContractNumber.Create(2027, 101);

        Assert.AreEqual("CG-2027-000101-7", number.Value);
        Assert.AreEqual("CG-2027-000101-7", number.ToString());
        Assert.IsTrue(ContractNumber.TryParse(" cg-2027-000101-7 ", out var parsed));
        Assert.AreEqual(number, parsed);
        Assert.AreEqual(number, ContractNumber.Parse("CG-2027-000101-7"));
        Assert.AreEqual("CG-2027-000104-1", ContractNumber.Create(2027, 104).Value);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("CG-2027-000101-4")]
    [DataRow("CG-2027-101-7")]
    [DataRow("XX-2027-000101-7")]
    public void TypingMistakesAreNotContractNumbers(string? text)
    {
        Assert.IsFalse(ContractNumber.TryParse(text, out var number));
        Assert.IsNull(number);
    }

    [TestMethod]
    public void ContractNumbersHaveLimits()
    {
        Assert.ThrowsException<FormatException>(() => ContractNumber.Parse("CG-2027-000101-4"));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => ContractNumber.Create(1999, 1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => ContractNumber.Create(10000, 1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => ContractNumber.Create(2027, 0));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => ContractNumber.Create(2027, 1_000_000));
    }

    [TestMethod]
    public void NationalIdsAndPhonesAreValidated()
    {
        var nationalId = new NationalId("85010112345");
        var phone = new PhoneNumber("+53 5 123-4567");

        Assert.AreEqual("*******2345", nationalId.Masked);
        Assert.AreEqual("85010112345", nationalId.ToString());
        Assert.AreEqual("+5351234567", phone.Value);
        Assert.AreEqual("+5351234567", phone.ToString());
        Assert.AreEqual(new PhoneNumber("+5351234567"), phone);
        Assert.AreEqual(new NationalId("85010112345"), nationalId);
        Assert.ThrowsException<ArgumentException>(() => new NationalId("8501011234"));
        Assert.ThrowsException<ArgumentNullException>(() => new NationalId(null!));
        Assert.ThrowsException<ArgumentException>(() => new PhoneNumber("5351234567"));
        Assert.ThrowsException<ArgumentNullException>(() => new PhoneNumber(null!));
    }

    [TestMethod]
    public void CreateBuildsAnActiveFamilyContractAndRaisesItsEvent()
    {
        var key = Guid.CreateVersion7();

        var contract = Contract.Create(ContractNumber.Create(2027, 1), Family(), true, "2026-12", Now, key);

        Assert.AreEqual(ContractStatus.Active, contract.Status);
        Assert.AreEqual(CustomerSegment.Family, contract.Segment);
        Assert.IsNull(contract.BusinessType);
        Assert.IsNull(contract.BusinessName);
        Assert.IsNull(contract.TaxId);
        Assert.AreEqual("María Pérez García", contract.HolderFullName);
        Assert.AreEqual("maria@example.com", contract.Email);
        Assert.AreEqual("Calle 1 # 23", contract.Address);
        Assert.AreEqual(Municipality, contract.MunicipalityId);
        Assert.AreEqual("en", contract.LanguageCode);
        Assert.AreEqual("en", contract.TermsLanguageCode);
        Assert.AreEqual("2026-12", contract.TermsVersion);
        Assert.AreEqual(Now, contract.TermsAcceptedAt);
        Assert.AreEqual(key, contract.IdempotencyKey);
        Assert.AreEqual(0, contract.RowVersion);
        Assert.IsTrue(contract.CanBuy);
        Assert.AreEqual("M. Pérez G.", contract.HolderMaskedName);
        var created = (CreatedContractDomainEvent)contract.DomainEvents.Single();
        Assert.AreEqual(contract.Id, created.ContractId);
        Assert.AreEqual(Now, created.OccurredAt);
    }

    [TestMethod]
    public void BusinessesNeedTheirNameAndType()
    {
        var business = Family() with { Segment = CustomerSegment.Business, BusinessType = BusinessType.Restaurant, BusinessName = " Paladar El Sol ", TaxId = " 123 " };

        var contract = Contract.Create(ContractNumber.Create(2027, 2), business, true, "2026-12", Now, Guid.CreateVersion7());
        var withoutTaxId = Contract.Create(ContractNumber.Create(2027, 3), business with { TaxId = " " }, true, "2026-12", Now, Guid.CreateVersion7());
        var withoutName = Assert.ThrowsException<ComgasException>(() => Contract.Create(ContractNumber.Create(2027, 4), business with { BusinessName = " " }, true, "v", Now, Guid.CreateVersion7()));
        var withoutType = Assert.ThrowsException<ComgasException>(() => Contract.Create(ContractNumber.Create(2027, 4), business with { BusinessType = null }, true, "v", Now, Guid.CreateVersion7()));

        Assert.AreEqual(BusinessType.Restaurant, contract.BusinessType);
        Assert.AreEqual("Paladar El Sol", contract.BusinessName);
        Assert.AreEqual("123", contract.TaxId);
        Assert.IsNull(withoutTaxId.TaxId);
        Assert.AreEqual(ComgasErrors.ContractBusinessDataRequired, withoutName.ErrorType);
        Assert.AreEqual(ComgasErrors.ContractBusinessDataRequired, withoutType.ErrorType);
    }

    [TestMethod]
    public void CreateChecksTermsNameEmailAndAddress()
    {
        var number = ContractNumber.Create(2027, 5);
        var key = Guid.CreateVersion7();

        var terms = Assert.ThrowsException<ComgasException>(() => Contract.Create(number, Family(), false, "v", Now, key));

        Assert.AreEqual(ComgasErrors.TermsNotAccepted, terms.ErrorType);
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { HolderFullName = "M" }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { HolderFullName = null! }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { HolderFullName = new string('a', 121) }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { Email = "no-es-un-correo" }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { Email = null! }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { Email = new string('a', 250) + "@example.com" }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family() with { Address = " " }, true, "v", Now, key));
        Assert.ThrowsException<ArgumentException>(() => Contract.Create(number, Family(), true, " ", Now, key));
        Assert.ThrowsException<ArgumentNullException>(() => Contract.Create(null!, Family(), true, "v", Now, key));
        Assert.ThrowsException<ArgumentNullException>(() => Contract.Create(number, null!, true, "v", Now, key));
    }

    [TestMethod]
    [DataRow("Ana", "A.")]
    [DataRow("Ana López", "A. López")]
    [DataRow("María José Pérez García", "M. J. Pérez G.")]
    [DataRow(" luis  díaz  soto ", "L. díaz S.")]
    public void MaskedNamesKeepOnlyTheFirstSurname(string fullName, string masked)
    {
        Assert.AreEqual(masked, Contract.MaskName(fullName));
        Assert.ThrowsException<ArgumentNullException>(() => Contract.MaskName(null!));
    }

    [TestMethod]
    public void StatusChangesStopAtTermination()
    {
        var contract = Contract.Create(ContractNumber.Create(2027, 6), Family(), true, "v", Now, Guid.CreateVersion7());

        contract.ChangeStatus(ContractStatus.Suspended);
        var suspended = Assert.ThrowsException<ConflictException>(contract.EnsureCanBuy);
        contract.ChangeStatus(ContractStatus.Active);
        contract.EnsureCanBuy();
        contract.ChangeStatus(ContractStatus.Terminated);
        contract.ChangeStatus(ContractStatus.Terminated);
        var reopened = Assert.ThrowsException<ConflictException>(() => contract.ChangeStatus(ContractStatus.Active));

        Assert.AreEqual(ComgasErrors.ContractNotActive, suspended.ErrorType);
        Assert.AreEqual(ComgasErrors.ContractInvalidStatusTransition, reopened.ErrorType);
        Assert.AreEqual(ContractStatus.Terminated, contract.Status);
    }

    [TestMethod]
    public void TheTeamSuspendsAndReactivatesWithAReason()
    {
        var contract = Contract.Create(ContractNumber.Create(2027, 6), Family(), true, "v", Now, Guid.CreateVersion7());

        contract.ChangeStatus(ContractStatus.Suspended, " Datos falsos ");
        contract.ChangeStatus(ContractStatus.Suspended, "Otra vez");
        contract.ChangeStatus(ContractStatus.Active, "Aclarado");

        CollectionAssert.AreEqual(new[] { "Suspended Datos falsos", "Active Aclarado" }, contract.Changes.Select(change => $"{change.StatusTo} {change.Note}").ToArray());
        Assert.IsTrue(contract.Changes.All(change => change.ContractId == contract.Id && change.ChangedFields is null));
        Assert.ThrowsException<ComgasException>(contract.Changes[0].Delete);
        Assert.ThrowsException<ArgumentException>(() => contract.ChangeStatus(ContractStatus.Suspended, " "));
    }

    [TestMethod]
    public void CorrectionsKeepTheSegmentAndRecordWhatChanged()
    {
        var contract = Contract.Create(ContractNumber.Create(2027, 6), Family(), true, "v", Now, Guid.CreateVersion7());

        contract.Correct(Family(), "Nada");
        contract.Correct(Family() with { Segment = CustomerSegment.Business, Phone = new PhoneNumber("+5359999999"), Address = "Calle 2 # 1" }, "Se mudó");

        var change = contract.Changes.Single();
        Assert.AreEqual("Phone,Address", change.ChangedFields);
        Assert.AreEqual("Se mudó", change.Note);
        Assert.IsNull(change.StatusTo);
        Assert.AreEqual(CustomerSegment.Family, contract.Segment);
        Assert.AreEqual("+5359999999", contract.Phone.Value);
        Assert.ThrowsException<ArgumentNullException>(() => contract.Correct(null!, "Nota"));

        contract.ChangeStatus(ContractStatus.Terminated);
        Assert.AreEqual(ComgasErrors.ContractInvalidStatusTransition, Assert.ThrowsException<ConflictException>(() => contract.Correct(Family(), "Tarde")).ErrorType);
    }

    [TestMethod]
    public void PurchaseRulesFollowTheSegmentAndTheHeldCylinders()
    {
        var family = Contract.Create(ContractNumber.Create(2027, 7), Family(), true, "v", Now, Guid.CreateVersion7());
        var business = Contract.Create(ContractNumber.Create(2027, 8), Family() with { Segment = CustomerSegment.Business, BusinessType = BusinessType.Hostel, BusinessName = "Hostal" }, true, "v", Now, Guid.CreateVersion7());

        Assert.AreEqual(2, ContractPurchaseRules.MaxItems(family, ProductType.NewCylinderWithGas, 0));
        Assert.AreEqual(1, ContractPurchaseRules.MaxItems(family, ProductType.NewCylinderWithGas, 1));
        Assert.AreEqual(0, ContractPurchaseRules.MaxItems(family, ProductType.NewCylinderWithGas, 3));
        Assert.AreEqual(0, ContractPurchaseRules.MaxItems(family, ProductType.Refill, 0));
        Assert.AreEqual(2, ContractPurchaseRules.MaxItems(family, ProductType.Refill, 2));
        Assert.AreEqual(10, ContractPurchaseRules.MaxItems(family, ProductType.InstallationModule, 0));
        Assert.AreEqual(10, ContractPurchaseRules.MaxItems(business, ProductType.NewCylinderWithGas, 0));
        Assert.AreEqual(10, ContractPurchaseRules.MaxItems(business, ProductType.Refill, 12));
        business.ChangeStatus(ContractStatus.Suspended);
        Assert.AreEqual(0, ContractPurchaseRules.MaxItems(business, ProductType.InstallationModule, 0));
        Assert.ThrowsException<ArgumentNullException>(() => ContractPurchaseRules.MaxItems(null!, ProductType.Refill, 0));
    }

    [TestMethod]
    public void TheChosenPickupPointIsRemembered()
    {
        var contract = Contract.Create(ContractNumber.Create(2027, 9), Family(), true, "v", Now, Guid.CreateVersion7());
        var point = Guid.CreateVersion7();

        contract.PreferPickupPoint(point);

        Assert.AreEqual(point, contract.PreferredPickupPointId);
    }

    [TestMethod]
    public async Task GeneratorTakesTheNextSequenceOfTheYear()
    {
        var generator = new ContractNumberGenerator(new FakeSequence());

        var number = await generator.Next(2027, CancellationToken.None);

        Assert.AreEqual("CG-2027-000042-3", number.Value);
    }

    [TestMethod]
    public void AContractBelongsToOneAccountAndIsAddedWithTheHoldersNationalId()
    {
        var contract = Contract.Create(ContractNumber.Create(2027, 3), Family(), true, "2026-12", Now, Guid.CreateVersion7());
        var owner = Guid.CreateVersion7();

        Assert.IsNull(contract.OwnerUserId);
        Assert.IsTrue(contract.IsHeldBy(" 85010112345 "));
        Assert.IsFalse(contract.IsHeldBy("85010112346"));
        Assert.IsFalse(contract.IsHeldBy(null!));

        contract.AssignTo(owner);
        contract.AssignTo(owner);

        Assert.AreEqual(owner, contract.OwnerUserId);
        Assert.AreEqual(ComgasErrors.ContractAlreadyLinked, Assert.ThrowsException<ConflictException>(() => contract.AssignTo(Guid.CreateVersion7())).ErrorType);
    }

    private static ContractDetails Family() =>
        new(CustomerSegment.Family, BusinessType.Church, "Ignorado", "999", " María Pérez García ", new NationalId("85010112345"), new PhoneNumber("+5351234567"), " maria@example.com ", Municipality, " Calle 1 # 23 ", "en");

    private sealed class FakeSequence : IContractNumberSequence
    {
        public Task<int> Next(int year, CancellationToken cancellationToken) => Task.FromResult(42);
    }
}
