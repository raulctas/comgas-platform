using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Accounts;
using Comgas.Infrastructure.Emails;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Integration.Tests.Persistence;

/// <summary>comgas.host create-admin: el primer administrador sin correo, contra MySQL.</summary>
[TestClass]
public sealed class TestFirstAdministrator : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task TheFirstAdministratorGetsAPasswordLinkWithoutAnyEmail()
    {
        await using var context = await NewDatabase("comgas_first_admin");

        var link = await Invite(context, " Admin@Comgas.Example ", "Raúl Administrador");

        StringAssert.StartsWith(link, "https://test.energycomgas.com/reset-password?email=admin%40comgas.example&token=");
        StringAssert.EndsWith(link, "&invite=1");
        await using var check = await Context("comgas_first_admin");
        var administrator = await check.Set<User>().SingleAsync();
        Assert.AreEqual(AccountRole.Administrator, administrator.Role);
        Assert.AreEqual("Raúl Administrador", administrator.FullName);
        Assert.AreEqual(Now.AddHours(48), administrator.PasswordTokenExpiresAt);
        Assert.AreEqual(0, await check.Set<OutboxEmail>().CountAsync());

        // El enlace del paso anterior sirve para crear la contraseña.
        var token = Uri.UnescapeDataString(link.Split("token=")[1].Split('&')[0]);
        administrator.ResetPassword(token, "hash", Now.AddHours(1));
    }

    [TestMethod]
    public async Task TheLinkIsGivenAgainUntilThePasswordExistsAndOnlyToThatAdministrator()
    {
        await using var context = await NewDatabase("comgas_first_admin_again");
        var first = await Invite(context, "admin@comgas.example", "Admin");

        var second = await Invite(context, "admin@comgas.example", "Admin");

        Assert.AreNotEqual(first, second);
        await using (var check = await Context("comgas_first_admin_again"))
        {
            Assert.AreEqual(1, await check.Set<User>().CountAsync());
        }

        var other = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "otra@comgas.example", "Otra"));
        StringAssert.Contains(other.Message, "already an administrator");

        var administrator = await context.Set<User>().SingleAsync();
        administrator.ChangePassword("hash");
        await UnitOfWork(context).CommitAsync(CancellationToken);
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "admin@comgas.example", "Admin"));
    }

    [TestMethod]
    public async Task AManagerOrADeactivatedAdministratorIsNotReinvitedHere()
    {
        await using var context = await NewDatabase("comgas_first_admin_staff");
        var users = new UserRepository(context);
        users.Insert(User.InviteStaff("gestor@comgas.example", "Gestor", AccountRole.Manager, "es"));
        var former = User.InviteStaff("antiguo@comgas.example", "Antiguo", AccountRole.Administrator, "es");
        former.Deactivate();
        users.Insert(former);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "gestor@comgas.example", "Gestor"));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "antiguo@comgas.example", "Antiguo"));
    }

    private Task<string> Invite(ComgasDbContext context, string email, string name)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        var links = new AccountLinks(Options.Create(new EmailOptions { WebUrl = "https://test.energycomgas.com" }));
        return new FirstAdministrator(UnitOfWork(context), new UserRepository(context), links, clock.Object).InviteAsync(email, name, CancellationToken);
    }

    private static UnitOfWork UnitOfWork(ComgasDbContext context)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        return new UnitOfWork(context, clock.Object, Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());
    }

    private async Task<ComgasDbContext> NewDatabase(string database)
    {
        var context = await Context(database);
        await context.Database.EnsureDeletedAsync(CancellationToken);
        await context.Database.MigrateAsync(CancellationToken);
        return context;
    }

    private static Task<ComgasDbContext> Context(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        return Task.FromResult(new ComgasDbContext(options.Options));
    }
}
