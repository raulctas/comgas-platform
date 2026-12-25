using System.Text;
using Comgas.Infrastructure.Accounts;
using Comgas.Infrastructure.Emails;
using Comgas.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Tests.Accounts;

[TestClass]
public sealed class TestAccountAdapters
{
    /// <summary>Clave de los vectores de prueba de la RFC 6238 (HMAC-SHA1), en Base32.</summary>
    private const string RfcSecret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [TestMethod]
    public void ThePasswordHashIsSaltedAndOnlyTheRightPasswordVerifies()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("correct horse battery");

        StringAssert.StartsWith(hash, "pbkdf2-sha256$600000$");
        Assert.AreNotEqual(hash, hasher.Hash("correct horse battery"));
        Assert.IsTrue(hasher.Verify(hash, "correct horse battery"));
        Assert.IsFalse(hasher.Verify(hash, "correct horse battery!"));
    }

    [TestMethod]
    [DataRow("pbkdf2-sha256$600000$c2FsdA==")]
    [DataRow("bcrypt$600000$c2FsdA==$aGFzaA==")]
    [DataRow("pbkdf2-sha256$many$c2FsdA==$aGFzaA==")]
    public void AnUnknownHashFormatNeverVerifies(string hash) =>
        Assert.IsFalse(new Pbkdf2PasswordHasher().Verify(hash, "anything"));

    [TestMethod]
    [DataRow(59L, "287082")]
    [DataRow(1111111109L, "081804")]
    [DataRow(1111111111L, "050471")]
    [DataRow(1234567890L, "005924")]
    [DataRow(2000000000L, "279037")]
    public void TheCodesMatchTheRfc6238TestVectors(long unixSeconds, string expected) =>
        Assert.AreEqual(expected, TotpAuthenticator.Code(Encoding.ASCII.GetBytes("12345678901234567890"), unixSeconds / 30));

    [TestMethod]
    public void VerifyAcceptsTheCurrentStepAndOneStepEitherSide()
    {
        var totp = Totp();
        var now = DateTime.UnixEpoch.AddSeconds(59);

        Assert.AreEqual(1L, totp.Verify(RfcSecret, "287082", now));
        Assert.AreEqual(0L, totp.Verify(RfcSecret, "755224", now));
        Assert.AreEqual(2L, totp.Verify(RfcSecret, TotpAuthenticator.Code(Encoding.ASCII.GetBytes("12345678901234567890"), 2), now));
        Assert.IsNull(totp.Verify(RfcSecret, "287082", now.AddMinutes(5)));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("28708")]
    [DataRow("28708a")]
    public void VerifyRejectsCodesThatAreNotSixDigits(string? code) =>
        Assert.IsNull(Totp().Verify(RfcSecret, code!, DateTime.UnixEpoch.AddSeconds(59)));

    [TestMethod]
    public void GeneratedSecretsAreTwentyRandomBytesInBase32()
    {
        var totp = Totp();

        var secret = totp.GenerateSecret();

        Assert.AreEqual(32, secret.Length);
        Assert.AreNotEqual(secret, totp.GenerateSecret());
        Assert.AreEqual(20, TotpAuthenticator.FromBase32(secret).Length);
    }

    [TestMethod]
    [DataRow("f", "MY")]
    [DataRow("fo", "MZXQ")]
    [DataRow("foobar", "MZXW6YTBOI")]
    [DataRow("12345678901234567890", RfcSecret)]
    public void Base32FollowsRfc4648WithoutPadding(string text, string expected)
    {
        Assert.AreEqual(expected, TotpAuthenticator.ToBase32(Encoding.ASCII.GetBytes(text)));
        Assert.AreEqual(text, Encoding.ASCII.GetString(TotpAuthenticator.FromBase32(expected.ToLowerInvariant() + "==")));
    }

    [TestMethod]
    public void TheProvisioningUriNamesTheIssuerAndTheAccount()
    {
        Assert.AreEqual(
            "otpauth://totp/ENERGY%20COMGAS:ana%40comgas.example?secret=ABC&issuer=ENERGY%20COMGAS&digits=6&period=30",
            Totp("ENERGY COMGAS").ProvisioningUri("ABC", "ana@comgas.example"));
        StringAssert.StartsWith(Totp(null!).ProvisioningUri("ABC", "ana@comgas.example"), "otpauth://totp/Energy%20Comgas:");
        StringAssert.StartsWith(Totp(string.Empty).ProvisioningUri("ABC", "ana@comgas.example"), "otpauth://totp/Energy%20Comgas:");
    }

    [TestMethod]
    public void ThePasswordLinkGoesToTheWebAndMarksInvitations()
    {
        var links = new AccountLinks(Options.Create(new EmailOptions { WebUrl = "https://comgas.example/" }));

        Assert.AreEqual("https://comgas.example/reset-password?email=ana%2B1%40comgas.example&token=a%2Fb", links.PasswordUrl("ana+1@comgas.example", "a/b", isInvitation: false));
        Assert.AreEqual("https://comgas.example/reset-password?email=ana%40comgas.example&token=t&invite=1", links.PasswordUrl("ana@comgas.example", "t", isInvitation: true));
    }

    [TestMethod]
    public void ProtectedSecretsAreUnreadableAndRoundTrip()
    {
        var protector = new DataProtectionSecretProtector(new EphemeralDataProtectionProvider());

        var protectedSecret = protector.Protect(RfcSecret);

        Assert.IsFalse(protectedSecret.Contains(RfcSecret, StringComparison.Ordinal));
        Assert.AreEqual(RfcSecret, protector.Unprotect(protectedSecret));
    }

    private static TotpAuthenticator Totp(string issuer = "COMGAS") => new(Options.Create(new EmailOptions { FromName = issuer }));
}
