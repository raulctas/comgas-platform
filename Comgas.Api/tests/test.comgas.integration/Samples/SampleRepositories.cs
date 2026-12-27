using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

internal sealed class SampleOrderRepository(SampleContext context) : EfRepository<SampleOrder>(context)
{
    protected override IQueryable<SampleOrder> Query => Set.Include(order => order.Lines);
}

/// <summary>Sin entidades internas: usa la consulta por defecto del repositorio base.</summary>
internal sealed class SampleCustomerRepository(SampleContext context) : EfRepository<SampleCustomer>(context);
