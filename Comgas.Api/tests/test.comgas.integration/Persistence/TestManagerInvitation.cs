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

/// <summary>comgas.host create-manager: un gestor sin correo, contra MySQL.</summary>
[TestClass]
public sealed class TestManagerInvitation : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task AManagerGetsAPasswordLinkWithoutAnyEmailAndAgainUntilThePasswordExists()
    {
        await using var context = await NewDatabase("comgas_manager_invite");

        var link = await Invite(context, " Perucho@Comgas.Example ", "Perucho");
        var again = await Invite(context, "perucho@comgas.example", "Perucho");

        StringAssert.StartsWith(link, "https://test.energycomgas.com/reset-password?email=perucho%40comgas.example&token=");
        Assert.AreNotEqual(link, again);
        await using (var check = await Context("comgas_manager_invite"))
        {
            var manager = await check.Set<User>().SingleAsync();
            Assert.AreEqual(AccountRole.Manager, manager.Role);
            Assert.AreEqual("Perucho", manager.FullName);
            Assert.AreEqual(Now.AddHours(48), manager.PasswordTokenExpiresAt);
            Assert.AreEqual(0, await check.Set<OutboxEmail>().CountAsync());
        }

        // Puede haber más de un gestor.
        await Invite(context, "otro@comgas.example", "Otro");

        var manager2 = await context.Set<User>().SingleAsync(user => user.Email == "perucho@comgas.example");
        manager2.ChangePassword("hash");
        await UnitOfWork(context).CommitAsync(CancellationToken);
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "perucho@comgas.example", "Perucho"));
    }

    [TestMethod]
    public async Task AnAdministratorOrADeactivatedManagerIsNotTurnedIntoAManagerHere()
    {
        await using var context = await NewDatabase("comgas_manager_invite_staff");
        var users = new UserRepository(context);
        users.Insert(User.InviteStaff("admin@comgas.example", "Admin", AccountRole.Administrator, "es"));
        var former = User.InviteStaff("antiguo@comgas.example", "Antiguo", AccountRole.Manager, "es");
        former.Deactivate();
        users.Insert(former);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "admin@comgas.example", "Admin"));
        StringAssert.Contains(error.Message, "not a manager waiting");
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Invite(context, "antiguo@comgas.example", "Antiguo"));
    }

    private Task<string> Invite(ComgasDbContext context, string email, string name)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        var links = new AccountLinks(Options.Create(new EmailOptions { WebUrl = "https://test.energycomgas.com" }));
        return new ManagerInvitation(UnitOfWork(context), new UserRepository(context), links, clock.Object).InviteAsync(email, name, CancellationToken);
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
