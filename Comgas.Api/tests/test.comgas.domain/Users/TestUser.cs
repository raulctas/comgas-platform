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
    }

    [TestMethod]
    public void OnlyStaffRolesChangeAndDeactivationKeepsTheUser()
    {
        var user = Staff();

        user.ChangeRole(AccountRole.Administrator);
        user.Deactivate();

        Assert.AreEqual(AccountRole.Administrator, user.Role);
        Assert.IsFalse(user.IsActive);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => user.ChangeRole(AccountRole.Customer));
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

    private static User Staff() => User.InviteStaff("ana@comgas.example", "Ana", AccountRole.Manager, "es");
}
