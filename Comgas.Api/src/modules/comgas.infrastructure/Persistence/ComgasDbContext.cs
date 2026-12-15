using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Complaints;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Invoices;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Comgas.Infrastructure.Persistence;

/// <summary>La base de datos de Comgas. Cada agregado añade su configuración en Persistence/Configurations.</summary>
public sealed class ComgasDbContext(DbContextOptions<ComgasDbContext> options) : ComgasDbContextBase(options)
{
    /// <summary>MySQL: error 1062 (Duplicate entry).</summary>
    public override bool IsDuplicateKey(DbUpdateException exception) =>
        exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry };

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasEnumerationTable<OrderStatus>()
            .HasEnumerationTable<OrderEventType>()
            .HasEnumerationTable<ProductType>()
            .HasEnumerationTable<CustomerSegment>()
            .HasEnumerationTable<BusinessType>()
            .HasEnumerationTable<ContractStatus>()
            .HasEnumerationTable<DeliveryCylinderDirection>()
            .HasEnumerationTable<PaymentKind>()
            .HasEnumerationTable<PaymentProvider>()
            .HasEnumerationTable<PaymentStatus>()
            .HasEnumerationTable<ComplaintType>()
            .HasEnumerationTable<ComplaintStatus>()
            .HasEnumerationTable<OutboxEmailStatus>()
            .HasEnumerationTable<WeekDay>()
            .HasEnumerationTable<ContactChannel>()
            .HasEnumerationTable<ContactResult>()
            .HasEnumerationTable<ElectronicInvoiceStatus>()
            .HasEnumerationTable<InvoiceKind>()
            .HasEnumerationTable<Domain.Users.AccountRole>();

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ComgasDbContext).Assembly);
    }
}
