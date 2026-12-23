using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Payments;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(ComgasDbContext context) : EfRepository<Payment>(context), IPaymentRepository;
