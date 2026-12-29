using AutoFixture;
using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Security;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Application.Tests.Business.Accounts;

/// <summary>
/// Cuentas de cliente: aún no hay forma de crearlas (llegan con el pago), así que se construyen a mano para probar que
/// los casos de uso de gestores no las tratan como tales.
/// </summary>
internal static class CustomerAccount
{
    public static User Create()
    {
        var user = (User)Activator.CreateInstance(typeof(User), nonPublic: true)!;
        Set(user, nameof(User.Id), Guid.CreateVersion7());
        Set(user, nameof(User.Email), "ana@example.com");
        Set(user, nameof(User.FullName), "Ana Payer");
        Set(user, nameof(User.LanguageCode), "es");
        Set(user, nameof(User.Role), AccountRole.Customer);
        Set(user, nameof(User.IsActive), true);
        Set(user, nameof(User.PasswordHash), "hash");
        return user;
    }

    private static void Set(User user, string property, object value)
    {
        for (var type = typeof(User); type is not null; type = type.BaseType)
        {
            if (type.GetProperty(property, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly) is { } info)
            {
                info.SetValue(user, value);
                return;
            }
        }
    }
}

[TestClass]
public sealed class TestCustomerLogin : CommandHandlerTesterBase<LoginCommandHandler>
{
    [TestMethod]
    public async Task ACustomerSignsInWithoutTwoFactor()
    {
        var customer = CustomerAccount.Create();
        GetMock<IUserRepository>().Setup(users => users.FindByEmail("ana@example.com", CancellationToken)).ReturnsAsync(customer);
        GetMock<IPasswordHasher>().Setup(hasher => hasher.Verify("hash", "secreto")).Returns(true);
        GetMock<IDateTimeProvider>().SetupGet(clock => clock.UtcNow).Returns(DateTime.UtcNow);
        GetMock<ITwoFactorAuthenticator>();
        GetMock<ISecretProtector>();
        GetMock<ISessionManager>();
        Fixture.Inject(Options.Create(new AccountOptions { AdministratorsRequireTwoFactor = true }));

        var signedIn = await Sut.Handle(new LoginCommand { Email = "Ana@Example.com", Password = "secreto" }, CancellationToken);

        Assert.AreEqual(UserRole.Customer, signedIn.Role);
        Assert.IsFalse(signedIn.TwoFactorSetupRequired);
        GetMock<ISessionManager>().Verify(sessions => sessions.SignIn(customer, false, CancellationToken));
    }
}

[TestClass]
public sealed class TestCustomerCurrentUser : QueryHandlerTesterBase<GetCurrentUserQueryHandler>
{
    [TestMethod]
    public async Task ACustomerNeverNeedsTwoFactorSetup()
    {
        var customer = CustomerAccount.Create();
        GetMock<IUserContextProvider>().Setup(context => context.GetRequiredUserId()).Returns(customer.Id);
        GetMock<IUserRepository>().Setup(users => users.GetById(customer.Id, CancellationToken)).ReturnsAsync(customer);
        Fixture.Inject(Options.Create(new AccountOptions { AdministratorsRequireTwoFactor = true }));

        var current = await Sut.Handle(new GetCurrentUserQuery(), CancellationToken);

        Assert.IsFalse(current.TwoFactorSetupRequired);
        Assert.AreEqual(UserRole.Customer, current.Role);
    }
}

[TestClass]
public sealed class TestUpdateCustomerProfile : CommandHandlerTesterBase<UpdateCustomerProfileCommandHandler>
{
    [TestMethod]
    public async Task ACustomerCorrectsTheirDetailsButNotTheEmail()
    {
        var customer = CustomerAccount.Create();
        GetMock<IUserContextProvider>().Setup(context => context.GetRequiredUserId()).Returns(customer.Id);
        GetMock<IUserRepository>().Setup(users => users.GetById(customer.Id, CancellationToken)).ReturnsAsync(customer);

        var updated = await Sut.Handle(new UpdateCustomerProfileCommand { FullName = " Ana Ruiz ", Phone = " +53 5 1 ", CountryId = "cu", LanguageCode = "en" }, CancellationToken);

        Assert.AreEqual(("Ana Ruiz", "+53 5 1", "CU", "en", "ana@example.com"), (updated.FullName, updated.Phone, updated.CountryId, updated.LanguageCode, updated.Email));
        VerifyCommitted();
        var withoutPhone = await Sut.Handle(new UpdateCustomerProfileCommand { FullName = "Ana Ruiz", Phone = " ", CountryId = "ES", LanguageCode = "es" }, CancellationToken);
        Assert.IsNull(withoutPhone.Phone);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestUpdateStaffProfile : CommandHandlerTesterBase<UpdateStaffProfileCommandHandler>
{
    [TestMethod]
    public async Task AManagerCorrectsTheirNameAndLanguageAndNothingElse()
    {
        var point = Guid.NewGuid();
        var manager = User.InviteStaff("rene@example.com", "Rene", AccountRole.Manager, "es");
        manager.AssignToPickupPoints([point]);
        GetMock<IUserContextProvider>().Setup(context => context.GetRequiredUserId()).Returns(manager.Id);
        GetMock<IUserRepository>().Setup(users => users.GetById(manager.Id, CancellationToken)).ReturnsAsync(manager);

        var updated = await Sut.Handle(new UpdateStaffProfileCommand { FullName = " René Pérez ", LanguageCode = "en" }, CancellationToken);

        Assert.AreEqual(("René Pérez", "en", "rene@example.com", UserRole.Manager), (updated.FullName, updated.LanguageCode, updated.Email, updated.Role));
        CollectionAssert.AreEqual(new[] { point }, updated.PickupPointIds.ToArray());
        VerifyCommitted();
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestAccountRoles
{
    [TestMethod]
    [DataRow(AccountRole.Customer, UserRole.Customer)]
    [DataRow(AccountRole.Manager, UserRole.Manager)]
    [DataRow(AccountRole.Administrator, UserRole.Administrator)]
    [DataRow(AccountRole.AdministrativeDirector, UserRole.AdministrativeDirector)]
    public void EachAccountRoleMapsToItsUserRole(AccountRole role, UserRole expected)
    {
        Assert.AreEqual(expected, role.ToUserRole());
        if (role != AccountRole.Customer)
        {
            Assert.AreEqual(role, expected.ToStaffRole());
        }
    }
}
