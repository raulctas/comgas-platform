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

/// <summary>comgas.host change-email: cambiar a mano el correo de una cuenta, contra MySQL.</summary>
[TestClass]
public sealed class TestManualEmailChange : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task AnAccountKeepsItsPasswordAndEntersWithTheNewEmail()
    {
        await using var context = await NewDatabase("comgas_change_email");
        var users = new UserRepository(context);
        var admin = User.InviteStaff("admin@comgas.example", "Admin", AccountRole.Administrator, "es");
        admin.ChangePassword("hash");
        admin.IssuePasswordToken(Now.AddDays(1));
        users.Insert(admin);
        users.Insert(User.InviteStaff("gestor@comgas.example", "Gestor", AccountRole.Manager, "es"));
        users.Insert(User.RegisterCustomer("cliente@comgas.example", "Cliente", "hash", null, "ES", "es", "v1", Now));
        var former = User.InviteStaff("antiguo@comgas.example", "Antiguo", AccountRole.Manager, "es");
        former.Deactivate();
        users.Insert(former);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        Assert.IsFalse(await Change(context, " Admin@Comgas.Example ", " Nuevo@Comgas.Example "));
        Assert.IsTrue(await Change(context, "cliente@comgas.example", "clienta@comgas.example"));

        await using var check = await Context("comgas_change_email");
        var saved = await check.Set<User>().SingleAsync(user => user.Id == admin.Id);
        Assert.AreEqual(("nuevo@comgas.example", "hash", null, null), (saved.Email, saved.PasswordHash, saved.PasswordTokenHash, saved.PasswordTokenExpiresAt));
        Assert.IsTrue(await check.Set<User>().AnyAsync(user => user.Email == "clienta@comgas.example" && user.PasswordHash == "hash" && !user.IsEmailConfirmed));
        await Fails(context, "nuevo@comgas.example", "gestor@comgas.example", "already belongs");
        foreach (var email in new[] { "admin@comgas.example", "cliente@comgas.example", "antiguo@comgas.example" })
        {
            await Fails(context, email, "otro@comgas.example", "no active account");
        }
    }

    private async Task Fails(ComgasDbContext context, string email, string newEmail, string message)
    {
        var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Change(context, email, newEmail));
        StringAssert.Contains(error.Message, message);
    }

    private Task<bool> Change(ComgasDbContext context, string email, string newEmail) =>
        new ManualEmailChange(UnitOfWork(context), new UserRepository(context)).ChangeAsync(email, newEmail, CancellationToken);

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
