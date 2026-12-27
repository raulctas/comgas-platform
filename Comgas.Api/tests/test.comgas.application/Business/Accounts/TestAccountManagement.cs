using AutoFixture;
using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Accounts.Management;
using Comgas.Application.Business.Security;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Accounts;

/// <summary>Las reglas que no se ven desde fuera; los flujos completos están en TestPeopleApi.</summary>
public abstract class AccountManagementTesterBase<THandler> : CommandHandlerTesterBase<THandler>
    where THandler : class
{
    protected AccountManagementTesterBase()
    {
        GetMock<IUserContextProvider>().SetupGet(context => context.UserId).Returns(Me.Id);
        GetMock<IOutboxEmailRepository>().Setup(outbox => outbox.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(email => Emails.Add(email.TemplateCode));
        GetMock<IAccountLinks>();
        GetMock<IDateTimeProvider>().SetupGet(clock => clock.UtcNow).Returns(DateTime.UtcNow);
        GetMock<ISessionManager>();
        foreach (var user in new[] { Me, Manager, Customer })
        {
            GetMock<IUserRepository>().Setup(users => users.GetById(user.Id, CancellationToken)).ReturnsAsync(user);
            GetMock<IUserRepository>().Setup(users => users.FindByEmail(user.Email, CancellationToken)).ReturnsAsync(user);
        }

        Fixture.Inject(new AccountMessages(GetMock<IOutboxEmailRepository>().Object, Mock.Of<IAccountLinks>(links =>
            links.PasswordUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()) == "https://comgas.example"
            && links.EmailConfirmationUrl(It.IsAny<Guid>(), It.IsAny<string>()) == "https://comgas.example"), GetMock<IDateTimeProvider>().Object));
    }

    protected User Me { get; } = User.InviteStaff("admin@comgas.example", "Admin", AccountRole.Administrator, "es");

    protected User Manager { get; } = User.InviteStaff("gestor@comgas.example", "Gestor", AccountRole.Manager, "es");

    protected User Customer { get; } = User.RegisterCustomer("lucia@example.com", "Lucía", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);

    protected List<string> Emails { get; } = [];

    protected void VerifyRevoked(User user, Times times) =>
        GetMock<ISessionManager>().Verify(sessions => sessions.RevokeAll(user.Id, CancellationToken), times);
}

[TestClass]
public sealed class TestUpdateStaffMember : AccountManagementTesterBase<UpdateStaffMemberCommandHandler>
{
    [TestMethod]
    public async Task ANewEmailSendsTheInvitationAgainAndTheRoleChangeClosesTheSessions()
    {
        await Sut.Handle(new UpdateStaffMemberCommand { UserId = Manager.Id, Email = " Nuevo@Comgas.Example ", FullName = "Gestora", Role = UserRole.Administrator }, CancellationToken);

        Assert.AreEqual(("nuevo@comgas.example", "Gestora", AccountRole.Administrator), (Manager.Email, Manager.FullName, Manager.Role));
        CollectionAssert.AreEqual(new[] { EmailTemplateCode.StaffInvite }, Emails);
        VerifyRevoked(Manager, Times.Once());
    }

    [TestMethod]
    public async Task NobodyChangesTheirOwnRoleButCorrectsTheirData()
    {
        var mine = new UpdateStaffMemberCommand { UserId = Me.Id, Email = "yo@comgas.example", FullName = "Yo", Role = UserRole.Manager };
        await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(mine, CancellationToken));
        VerifyNotCommitted();
        Me.ChangePassword("hash");

        await Sut.Handle(mine with { Role = UserRole.Administrator }, CancellationToken);

        Assert.AreEqual("yo@comgas.example", Me.Email);
        Assert.AreEqual(0, Emails.Count, "Quien ya tiene contraseña no necesita otro enlace.");
        VerifyRevoked(Me, Times.Never());
    }

    [TestMethod]
    public async Task WithTheSameEmailAndRoleNothingElseChanges()
    {
        GetMock<IUserContextProvider>().SetupGet(context => context.UserId).Returns((Guid?)null);
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        var point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0))], [], 1, false));
        GetMock<IPickupPointRepository>().Setup(points => points.GetByIds(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync([point]);

        await Sut.Handle(new UpdateStaffMemberCommand { UserId = Manager.Id, Email = Manager.Email, FullName = "Gestora", Role = UserRole.Manager, PickupPointIds = [point.Id] }, CancellationToken);

        Assert.AreEqual(("Gestora", point.Id), (Manager.FullName, Manager.PickupPointIds.Single()));
        Assert.AreEqual(0, Emails.Count);
        VerifyRevoked(Manager, Times.Never());
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(
            new UpdateStaffMemberCommand { UserId = Manager.Id, Email = Manager.Email, FullName = "Gestora", Role = UserRole.Manager, PickupPointIds = [point.Id, Guid.CreateVersion7()] }, CancellationToken));
    }

    [TestMethod]
    public async Task ACustomerIsNotManagedAsStaffAndTheEmailIsUnique()
    {
        var command = new UpdateStaffMemberCommand { UserId = Customer.Id, Email = "x@comgas.example", FullName = "X", Role = UserRole.Manager };
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(command, CancellationToken));
        await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => Sut.Handle(command with { UserId = Manager.Id, Email = Customer.Email }, CancellationToken));
        VerifyNotCommitted();
    }
}

[TestClass]
public sealed class TestDeleteCustomer : AccountManagementTesterBase<DeleteCustomerCommandHandler>
{
    [TestMethod]
    [DataRow(0, true, ContractStatus.Active)]
    [DataRow(1, false, ContractStatus.Terminated)]
    public async Task TheContractIsOnlyKeptIfItHasOrders(int orders, bool isDeleted, ContractStatus status)
    {
        var contract = ContractSamples.Family();
        GetMock<IContractRepository>().Setup(contracts => contracts.FindByOwner(Customer.Id, CancellationToken)).ReturnsAsync(contract);
        GetMock<IPeopleReadRepository>().Setup(people => people.CountOrders(contract.Id, CancellationToken)).ReturnsAsync(new ContractOrdersCount(orders, 0));
        GetMock<IContactRepository>().Setup(contacts => contacts.GetByOwner(Customer.Id, CancellationToken)).ReturnsAsync([]);

        await Sut.Handle(new DeleteCustomerCommand(Customer.Id), CancellationToken);

        Assert.IsTrue(Customer.Deleted);
        Assert.AreEqual((isDeleted, status), (contract.Deleted, contract.Status));
        VerifyRevoked(Customer, Times.Once());
    }
}

[TestClass]
public sealed class TestUpdateCustomer : AccountManagementTesterBase<UpdateCustomerCommandHandler>
{
    [TestMethod]
    public async Task OnlyANewEmailHasToBeConfirmed()
    {
        var command = new UpdateCustomerCommand { UserId = Customer.Id, Email = Customer.Email, FullName = "Lucía Soto", Phone = null, CountryId = "CU", LanguageCode = "en" };
        await Sut.Handle(command, CancellationToken);
        Assert.AreEqual(("Lucía Soto", "CU", "en"), (Customer.FullName, Customer.CountryId, Customer.LanguageCode));
        Assert.AreEqual(0, Emails.Count);
        VerifyRevoked(Customer, Times.Never());

        await Sut.Handle(command with { Email = "soto@example.com" }, CancellationToken);
        CollectionAssert.AreEqual(new[] { EmailTemplateCode.AccountVerify }, Emails);
        VerifyRevoked(Customer, Times.Once());
    }
}

[TestClass]
public sealed class TestDisableStaffTwoFactor : AccountManagementTesterBase<DisableStaffTwoFactorCommandHandler>
{
    [TestMethod]
    public async Task ItIsForSomebodyElse()
    {
        await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(new DisableStaffTwoFactorCommand(Me.Id), CancellationToken));
        VerifyNotCommitted();

        GetMock<IUserContextProvider>().SetupGet(context => context.UserId).Returns((Guid?)null);
        await Sut.Handle(new DisableStaffTwoFactorCommand(Manager.Id), CancellationToken);

        Assert.IsFalse(Manager.IsTwoFactorEnabled);
        VerifyRevoked(Manager, Times.Once());
    }
}
