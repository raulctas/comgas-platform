using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.PickupPoints;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Contratos de ejemplo de desarrollo, los mismos que los datos simulados de la web (Comgas.Front/src/data/contracts.ts):
/// uno por cada caso de la compra, con sus cilindros. Solo se cargan si no existen.
/// </summary>
public sealed class DevelopmentContracts(
    ComgasDbContext context,
    IUnitOfWork unitOfWork,
    IContractRepository contracts,
    ICylinderRepository cylinders,
    IPickupPointRepository pickupPoints,
    IDateTimeProvider clock) : IDevelopmentData
{
    private const int Year = 2027;

    private static readonly (int Sequence, CustomerSegment Segment, string? BusinessName, string Holder, string NationalId, int Province, int Municipality, int HeldCylinders, string? PickupPointCode, ContractStatus Status)[] Samples =
    [
        (101, CustomerSegment.Family, null, "María Pérez García", "85010112345", 6, 4, 0, null, ContractStatus.Active),
        (102, CustomerSegment.Family, null, "Yamila Rodríguez López", "90020223456", 6, 1, 2, "CFG-ABR", ContractStatus.Active),
        (103, CustomerSegment.Business, "Hostal La Ceiba", "Alberto Díaz Martínez", "75030334567", 3, 2, 3, null, ContractStatus.Active),
        (104, CustomerSegment.Family, null, "Rosa Gómez Pérez", "68040445678", 8, 7, 1, null, ContractStatus.Suspended),
    ];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        foreach (var sample in Samples)
        {
            var number = ContractNumber.Create(Year, sample.Sequence);
            if (await contracts.FindByNumber(number, cancellationToken) is not null)
            {
                continue;
            }

            var isBusiness = sample.Segment == CustomerSegment.Business;
            var details = new ContractDetails(
                sample.Segment,
                isBusiness ? BusinessType.Hostel : null,
                sample.BusinessName,
                null,
                sample.Holder,
                new NationalId(sample.NationalId),
                new PhoneNumber($"+535{sample.Sequence:D7}"),
                $"contrato{sample.Sequence}@example.com",
                CubaDivision.MunicipalityId(sample.Province, sample.Municipality),
                "Dirección de ejemplo",
                "es");
            var contract = Contract.Create(number, details, true, "2026-12", clock.UtcNow, Guid.CreateVersion7());
            contract.ClearDomainEvents();
            if (sample.PickupPointCode is not null && await pickupPoints.FindByCode(sample.PickupPointCode, cancellationToken) is { } point)
            {
                contract.PreferPickupPoint(point.Id);
            }

            contract.ChangeStatus(sample.Status);
            contracts.Insert(contract);
            for (var index = 1; index <= sample.HeldCylinders; index++)
            {
                var cylinder = Cylinder.Register($"DEV-{sample.Sequence}-{index}", Cylinder.NominalWeightKilograms, 12.5m);
                cylinder.AssignTo(contract.Id, null);
                cylinders.Insert(cylinder);
            }
        }

        await unitOfWork.CommitAsync(cancellationToken);

        // Que los contratos nuevos de 2027 no choquen con los de ejemplo.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO `ContractNumberSequences` (`Sequence_Year`, `Last_Value`) VALUES ({Year}, 104) ON DUPLICATE KEY UPDATE `Last_Value` = GREATEST(`Last_Value`, 104)",
            cancellationToken);
    }
}
