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

/// <summary>comgas.host confirm-email: confirmar a mano el correo de un cliente, contra MySQL.</summary>
[TestClass]
public sealed class TestManualEmailConfirmation : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task ACustomerEmailIsConfirmedByHandOnce()
    {
        await using var context = await NewDatabase("comgas_confirm_email");
        var users = new UserRepository(context);
        var customer = User.RegisterCustomer("luis@correo.example", "Luis", "hash", null, "ES", "es", "2026-12", Now);
        customer.IssueEmailConfirmationToken(Now.AddHours(24));
        users.Insert(customer);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        Assert.IsTrue(await Confirm(context, " Luis@Correo.Example "));
        Assert.IsFalse(await Confirm(context, "luis@correo.example"));

        await using var check = await Context("comgas_confirm_email");
        var saved = await check.Set<User>().SingleAsync();
        Assert.IsTrue(saved.IsEmailConfirmed);
        Assert.IsNull(saved.EmailTokenHash);
    }

    [TestMethod]
    public async Task OnlyAnActiveCustomerIsConfirmedHere()
    {
        await using var context = await NewDatabase("comgas_confirm_email_others");
        var users = new UserRepository(context);
        users.Insert(User.InviteStaff("perucho@comgas.example", "Perucho", AccountRole.Manager, "es"));
        var former = User.RegisterCustomer("antiguo@correo.example", "Antiguo", "hash", null, "ES", "es", "2026-12", Now);
        former.Deactivate();
        users.Insert(former);
        await UnitOfWork(context).CommitAsync(CancellationToken);

        foreach (var email in new[] { "perucho@comgas.example", "antiguo@correo.example", "nadie@correo.example" })
        {
            var error = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => Confirm(context, email));
            StringAssert.Contains(error.Message, "no active customer");
        }
    }

    private Task<bool> Confirm(ComgasDbContext context, string email) =>
        new ManualEmailConfirmation(UnitOfWork(context), new UserRepository(context)).ConfirmAsync(email, CancellationToken);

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
