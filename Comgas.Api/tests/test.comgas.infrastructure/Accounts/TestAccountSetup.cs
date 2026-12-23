using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Infrastructure.Tests.Accounts;

/// <summary>La puesta en marcha de las cuentas: dónde se guardan las claves y cuándo se invita al primer administrador.</summary>
[TestClass]
public sealed class TestAccountSetup
{
    [TestMethod]
    public void TheKeysGoToTheConfiguredFolderOnlyIfThereIsOne()
    {
        Assert.IsNull(KeyOptions(null).XmlRepository);
        Assert.IsNotNull(KeyOptions(Path.GetTempPath()).XmlRepository);
    }

    [TestMethod]
    [DataRow(null, false, false)]
    [DataRow("", false, false)]
    [DataRow("admin@comgas.example", true, false)]
    [DataRow("admin@comgas.example", false, true)]
    public async Task TheFirstAdministratorIsInvitedOnlyWithAnAddressAndNoOtherAdministrator(string? email, bool anyAdministrator, bool isInvited)
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        users.Setup(repository => repository.AnyAdministrator(CancellationToken.None)).ReturnsAsync(anyAdministrator);
        var emails = new Mock<IOutboxEmailRepository>();
        var links = Mock.Of<IAccountLinks>(accounts => accounts.PasswordUrl(It.IsAny<string>(), It.IsAny<string>(), true) == "https://comgas.example");
        var invitation = new AdministratorInvitation(
            unitOfWork.Object, users.Object, emails.Object, links, Mock.Of<IDateTimeProvider>(), Options.Create(new SeedOptions { AdministratorEmail = email }), NullLogger<AdministratorInvitation>.Instance);

        await invitation.LoadAsync(CancellationToken.None);

        var times = isInvited ? Times.Once() : Times.Never();
        users.Verify(repository => repository.Insert(It.Is<User>(user => user.Email == email && user.Role == AccountRole.Administrator)), times);
        emails.Verify(repository => repository.Insert(It.IsAny<OutboxEmail>()), times);
        unitOfWork.Verify(work => work.CommitAsync(CancellationToken.None), times);
    }

    private static KeyManagementOptions KeyOptions(string? keysPath)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataProtection:KeysPath"] = keysPath }).Build();
        using var provider = new ServiceCollection().AddLogging().AddComgasAccounts(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;
    }
}
