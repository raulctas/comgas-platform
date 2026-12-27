using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Users;

namespace Comgas.Domain.Tests.Users;

[TestClass]
public sealed class TestUser
{
    private static readonly DateTime Now = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void AnInvitedStaffMemberHasNoPasswordAndANormalizedEmail()
    {
        var user = User.InviteStaff("  Ana@Comgas.Example ", " Ana Gestora ", AccountRole.Manager, "es");

        Assert.AreEqual("ana@comgas.example", user.Email);
        Assert.AreEqual("Ana Gestora", user.FullName);
        Assert.IsTrue(user.IsStaff);
        Assert.IsTrue(user.IsActive);
        Assert.IsNull(user.PasswordHash);
        Assert.IsFalse(user.IsEmailConfirmed);
        Assert.IsTrue(User.InviteStaff("b@comgas.example", "B", AccountRole.Administrator, "en").IsStaff);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => User.InviteStaff("c@comgas.example", "C", AccountRole.Customer, "es"));
        Assert.ThrowsException<ArgumentException>(() => User.InviteStaff("c@comgas.example", " ", AccountRole.Manager, "es"));
        Assert.ThrowsException<ArgumentException>(() => User.NormalizeEmail(" "));
    }

    [TestMethod]
    public void AnInvitedCustomerIsPendingUntilTheyHaveAPassword()
    {
        var user = User.InviteCustomer(" Lucia@Example.com ", " Lucía ", " +53 5 1 ", "cu", "es");

        Assert.AreEqual(("lucia@example.com", "Lucía", "+53 5 1", "CU"), (user.Email, user.FullName, user.Phone, user.CountryId));
        Assert.IsFalse(user.IsStaff);
        Assert.IsTrue(user.IsInvitationPending);
        user.Rename(" Lucía Soto ");
        Assert.AreEqual("Lucía Soto", user.FullName);
        Assert.ThrowsException<ArgumentException>(() => user.Rename(" "));
        Assert.IsFalse(User.RegisterCustomer("ana@example.com", "Ana", "hash", null, "ES", "es", "2026-12", Now).IsInvitationPending);
    }

    [TestMethod]
    public void GivingTheAccessBackAlsoUnlocksTheAccount()
    {
        var user = Staff();
        for (var attempt = 0; attempt < User.MaxFailedAttempts; attempt++)
        {
            user.RegisterFailedLogin(Now);
        }

        user.Deactivate();
        user.Activate();

        Assert.IsTrue(user.IsActive);
        Assert.IsFalse(user.IsLockedOut(Now));
    }

    [TestMethod]
    public void FiveFailedLoginsInARowLockTheAccountForFifteenMinutes()
    {
        var user = Staff();
        for (var attempt = 1; attempt < User.MaxFailedAttempts; attempt++)
        {
            user.RegisterFailedLogin(Now);
        }

        Assert.AreEqual(4, user.FailedLoginAttempts);
        Assert.IsFalse(user.IsLockedOut(Now));

        user.RegisterFailedLogin(Now);

        Assert.AreEqual(0, user.FailedLoginAttempts);
        Assert.IsTrue(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.IsFalse(user.IsLockedOut(Now.AddMinutes(15)));

        user.RegisterSuccessfulLogin(Now.AddMinutes(16));

        Assert.IsNull(user.LockedUntil);
        Assert.AreEqual(Now.AddMinutes(16), user.LastLoginAt);
    }

    [TestMethod]
    public void ThePasswordTokenWorksOnceUntilItExpires()
    {
        var user = Staff();
        user.RegisterFailedLogin(Now);
        var token = user.IssuePasswordToken(Now.AddHours(1));

        Assert.AreEqual(43, token.Length);
        Assert.AreNotEqual(token, user.PasswordTokenHash);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ResetPassword("other", "hash", Now)).ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ResetPassword(null!, "hash", Now)).ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ResetPassword(token, "hash", Now.AddHours(1))).ErrorType);

        user.ResetPassword(token, "hash", Now);

        Assert.AreEqual("hash", user.PasswordHash);
        Assert.IsTrue(user.IsEmailConfirmed);
        Assert.AreEqual(0, user.FailedLoginAttempts);
        Assert.IsNull(user.PasswordTokenHash);
        Assert.IsNull(user.PasswordTokenExpiresAt);
        Assert.ThrowsException<ComgasException>(() => user.ResetPassword(token, "again", Now));
        Assert.ThrowsException<ComgasException>(() => user.ResetPassword(null!, "again", Now));
        Assert.ThrowsException<ArgumentException>(() => user.ChangePassword(" "));
    }

    [TestMethod]
    public void AChangedEmailIsConfirmedAgainOnlyByCustomers()
    {
        var customer = User.RegisterCustomer("cliente@comgas.example", "Cliente", "hash", null, "ES", "es", "v1", DateTime.UtcNow);

        var token = customer.IssueEmailConfirmationToken(DateTime.UtcNow.AddDays(1));
        customer.ChangeEmail(" Otro@Comgas.Example ");
        Assert.AreEqual("otro@comgas.example", customer.Email);
        Assert.ThrowsException<ComgasException>(() => customer.ConfirmEmail(token, DateTime.UtcNow));

        customer.MarkEmailConfirmed();
        customer.ChangeEmail("nuevo@comgas.example");
        Assert.IsFalse(customer.IsEmailConfirmed);
        foreach (var role in new[] { AccountRole.Manager, AccountRole.Administrator })
        {
            var staff = User.InviteStaff("antes@comgas.example", "Equipo", role, "es");
            staff.MarkEmailConfirmed();
            staff.ChangeEmail(" Despues@Comgas.Example ");
            Assert.AreEqual("despues@comgas.example", staff.Email);
            Assert.IsTrue(staff.IsEmailConfirmed);
        }
    }

    [TestMethod]
    public void TwoFactorIsSetUpBeforeItIsEnabledAndACodeIsNeverReused()
    {
        var user = Staff();

        Assert.AreEqual(ComgasErrors.TwoFactorSetupRequired, Assert.ThrowsException<ConflictException>(() => user.EnableTwoFactor(10)).ErrorType);

        user.StartTwoFactorSetup("protected");
        user.StartTwoFactorSetup("protected-again");
        user.EnableTwoFactor(10);

        Assert.IsTrue(user.IsTwoFactorEnabled);
        Assert.AreEqual("protected-again", user.TwoFactorSecretProtected);
        Assert.IsFalse(user.UseTwoFactorStep(10));
        Assert.IsTrue(user.UseTwoFactorStep(11));
        Assert.AreEqual(11L, user.TwoFactorLastStep);
        Assert.AreEqual(ComgasErrors.TwoFactorAlreadyEnabled, Assert.ThrowsException<ConflictException>(() => user.StartTwoFactorSetup("new")).ErrorType);
        Assert.ThrowsException<ArgumentException>(() => Staff().StartTwoFactorSetup(" "));

        Assert.IsTrue(user.DisableTwoFactor());
        Assert.IsFalse(user.IsTwoFactorEnabled);
        Assert.IsNull(user.TwoFactorSecretProtected);
        Assert.IsNull(user.TwoFactorLastStep);
        Assert.IsFalse(user.DisableTwoFactor());
    }

    [TestMethod]
    public void OnlyAnAdministratorWithoutTwoFactorMustSetItUpAndOnlyWhenItIsRequired()
    {
        var admin = User.InviteStaff("admin@comgas.example", "Admin", AccountRole.Administrator, "es");

        Assert.IsTrue(admin.MustSetUpTwoFactor(administratorsRequireTwoFactor: true));
        Assert.IsFalse(admin.MustSetUpTwoFactor(administratorsRequireTwoFactor: false));
        Assert.IsFalse(Staff().MustSetUpTwoFactor(administratorsRequireTwoFactor: true));

        admin.StartTwoFactorSetup("protected");
        admin.EnableTwoFactor(1);
        Assert.IsFalse(admin.MustSetUpTwoFactor(administratorsRequireTwoFactor: true));
    }

    [TestMethod]
    public void OnlyStaffRolesChangeAndDeactivationKeepsTheUser()
    {
        var user = Staff();
        var (first, second, third) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        user.AssignToPickupPoints([first, second, first]);
        user.ChangeRole(AccountRole.Manager);
        CollectionAssert.AreEquivalent(new[] { first, second }, user.PickupPointIds.ToArray());
        user.AssignToPickupPoints([second, third]);
        user.AssignToPickupPoints([second, third]);
        CollectionAssert.AreEquivalent(new[] { second, third }, user.PickupPointIds.ToArray());

        user.ChangeRole(AccountRole.Administrator);
        user.Deactivate();
        Assert.AreEqual(0, user.PickupPointIds.Count, "Solo los gestores tienen puntos.");
        Assert.ThrowsException<InvalidOperationException>(() => user.AssignToPickupPoints([first]));

        Assert.AreEqual(AccountRole.Administrator, user.Role);
        Assert.IsFalse(user.IsActive);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => user.ChangeRole(AccountRole.Customer));
        var customer = User.RegisterCustomer("lucia@example.com", "Lucía", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => customer.ChangeRole(AccountRole.Manager));
    }

    [TestMethod]
    public void ASessionRenewsUpToItsAbsoluteExpiry()
    {
        var userId = Guid.CreateVersion7();
        var session = UserSession.Open(userId, "key", [1], Now, Now.AddMinutes(30), Now.AddHours(8));

        Assert.AreEqual(userId, session.UserId);
        Assert.IsTrue(session.IsValid(Now.AddMinutes(29)));
        Assert.IsFalse(session.IsValid(Now.AddMinutes(30)));

        session.Renew([2], Now.AddMinutes(20), Now.AddMinutes(50));

        Assert.AreEqual(Now.AddMinutes(50), session.ExpiresAt);
        Assert.AreEqual(Now.AddMinutes(20), session.LastActivityAt);
        CollectionAssert.AreEqual(new byte[] { 2 }, session.TicketData);

        session.Renew([3], Now.AddHours(7.9), Now.AddHours(8.4));

        Assert.AreEqual(Now.AddHours(8), session.ExpiresAt);
        Assert.IsFalse(session.IsValid(Now.AddHours(8)));
    }

    [TestMethod]
    public void ARegisteredCustomerHasAPasswordAcceptedTermsAndAnUnconfirmedEmail()
    {
        var user = User.RegisterCustomer(" Luis@Correo.Example ", " Luis Pérez ", "hash", "  ", "es", "en", "2026-12", Now);

        Assert.AreEqual("luis@correo.example", user.Email);
        Assert.AreEqual("Luis Pérez", user.FullName);
        Assert.AreEqual(AccountRole.Customer, user.Role);
        Assert.IsFalse(user.IsStaff);
        Assert.IsFalse(user.MustSetUpTwoFactor(administratorsRequireTwoFactor: true));
        Assert.AreEqual("hash", user.PasswordHash);
        Assert.IsNull(user.Phone);
        Assert.AreEqual("ES", user.CountryId);
        Assert.AreEqual("en", user.LanguageCode);
        Assert.AreEqual(Now, user.TermsAcceptedAt);
        Assert.AreEqual("2026-12", user.TermsVersion);
        Assert.IsFalse(user.IsEmailConfirmed);
        Assert.AreEqual("+34 600 000 000", User.RegisterCustomer("a@b.example", "A", "h", " +34 600 000 000 ", "es", "es", "v", Now).Phone);
        Assert.ThrowsException<ArgumentException>(() => User.RegisterCustomer("a@b.example", " ", "h", null, "es", "es", "v", Now));
        Assert.ThrowsException<ArgumentException>(() => User.RegisterCustomer("a@b.example", "A", "h", null, " ", "es", "v", Now));
    }

    [TestMethod]
    public void TheEmailIsConfirmedOnceWithTheLatestLinkBeforeItExpires()
    {
        var user = User.RegisterCustomer("luis@correo.example", "Luis", "hash", null, "ES", "es", "2026-12", Now);
        var first = user.IssueEmailConfirmationToken(Now.AddHours(24));
        var token = user.IssueEmailConfirmationToken(Now.AddHours(24));

        Assert.AreEqual(64, user.EmailTokenHash!.Length);
        Assert.AreEqual(Now.AddHours(24), user.EmailTokenExpiresAt);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ConfirmEmail(first, Now)).ErrorType, "Un enlace nuevo anula el anterior.");
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ConfirmEmail(null!, Now)).ErrorType);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ConfirmEmail(token, Now.AddHours(24))).ErrorType);

        user.ConfirmEmail(token, Now.AddHours(23));

        Assert.IsTrue(user.IsEmailConfirmed);
        Assert.IsNull(user.EmailTokenHash);
        Assert.IsNull(user.EmailTokenExpiresAt);
        Assert.AreEqual(ComgasErrors.InvalidToken, Assert.ThrowsException<ComgasException>(() => user.ConfirmEmail(token, Now)).ErrorType);
        Assert.AreEqual(ComgasErrors.EmailAlreadyConfirmed, Assert.ThrowsException<ComgasException>(() => user.IssueEmailConfirmationToken(Now.AddHours(24))).ErrorType);
    }

    [TestMethod]
    public void AnEmailConfirmedByHandDropsThePendingLink()
    {
        var user = User.RegisterCustomer("luis@correo.example", "Luis", "hash", null, "ES", "es", "2026-12", Now);
        user.IssueEmailConfirmationToken(Now.AddHours(24));

        user.MarkEmailConfirmed();

        Assert.IsTrue(user.IsEmailConfirmed);
        Assert.IsNull(user.EmailTokenHash);
    }

    private static User Staff() => User.InviteStaff("ana@comgas.example", "Ana", AccountRole.Manager, "es");
}
