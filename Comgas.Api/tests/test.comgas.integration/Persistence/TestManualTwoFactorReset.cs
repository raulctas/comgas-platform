using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Comgas.Integration.Tests.Persistence;

/// <summary>comgas.host disable-two-factor: quitar a mano el doble factor de una cuenta, contra MySQL.</summary>
[TestClass]
public sealed class TestManualTwoFactorReset : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task TheTwoFactorOfAnActiveAccountIsRemovedOnce()
    {
        await using var context = await NewDatabase("comgas_disable_two_factor");
        var users = new UserRepository(context);
        var admin = User.InviteStaff("admin@comgas.example", "Admin", AccountRole.Administrator, "es");
        admin.StartTwoFactorSetup("protected");
        admin.EnableTwoFactor(10);
        users.Insert(admin);
        var former = User.InviteStaff("antiguo@comgas.example", "Antiguo", AccountRole.Manager, "es");
        former.Deactivate();
        users.Insert(former);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        Assert.IsTrue(await Disable(context, " Admin@Comgas.Example "));
        Assert.IsFalse(await Disable(context, "admin@comgas.example"));

        await using var check = await Context("comgas_disable_two_factor");
        var saved = await check.Set<User>().SingleAsync(user => user.Email == "admin@comgas.example");
        Assert.IsFalse(saved.IsTwoFactorEnabled);
        Assert.IsNull(saved.TwoFactorSecretProtected);

        foreach (var email in new[] { "antiguo@comgas.example", "nadie@comgas.example" })
        {
            var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Disable(context, email));
            StringAssert.Contains(error.Message, "no active account");
        }
    }

    private Task<bool> Disable(ComgasDbContext context, string email) =>
        new ManualTwoFactorReset(UnitOfWork(context), new UserRepository(context)).DisableAsync(email, CancellationToken);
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
