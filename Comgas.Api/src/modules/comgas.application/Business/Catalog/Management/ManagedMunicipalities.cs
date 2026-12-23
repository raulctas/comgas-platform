using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Locations;

namespace Comgas.Application.Business.Catalog.Management;

/// <summary>GET ~/management/municipalities: todos los municipios de Cuba, por provincia, con o sin servicio.</summary>
public sealed record GetManagedMunicipalitiesQuery : Query<IReadOnlyList<ManagedMunicipalityDto>>;

/// <summary>
/// IsActive: tiene servicio. Para que se pueda contratar hace falta además un punto abierto (OpenPickupPointsQuantity).
/// </summary>
public sealed record ManagedMunicipalityDto(
    Guid MunicipalityId,
    string MunicipalityName,
    Guid ProvinceId,
    string ProvinceName,
    bool IsActive,
    int OpenPickupPointsQuantity,
    int ContractsQuantity);

/// <summary>
/// PUT ~/management/municipalities/{municipalityId}/coverage: da o quita el servicio. Sin servicio no se contrata y sus
/// puntos no salen en la web; los contratos y los pedidos que ya hay siguen.
/// </summary>
public sealed record UpdateMunicipalityCoverageCommand : Command<ManagedMunicipalityDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid MunicipalityId { get; init; }

    [Required]
    public bool? IsActive { get; init; }
}

public sealed class GetManagedMunicipalitiesQueryHandler(ICatalogReadRepository catalog)
    : QueryHandler<GetManagedMunicipalitiesQuery, IReadOnlyList<ManagedMunicipalityDto>>
{
    public override Task<IReadOnlyList<ManagedMunicipalityDto>> Handle(GetManagedMunicipalitiesQuery query, CancellationToken cancellationToken) =>
        catalog.GetManagedMunicipalities(null, cancellationToken);
}

public sealed class UpdateMunicipalityCoverageCommandHandler(
    IUnitOfWork unitOfWork,
    IMunicipalityRepository municipalities,
    ICatalogReadRepository catalog) : CommandHandler<UpdateMunicipalityCoverageCommand, ManagedMunicipalityDto>(unitOfWork)
{
    public override async Task<ManagedMunicipalityDto> Handle(UpdateMunicipalityCoverageCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var municipality = await municipalities.GetById(command.MunicipalityId, cancellationToken);
        if (command.IsActive!.Value)
        {
            municipality.Activate();
        }
        else
        {
            municipality.Deactivate();
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        return (await catalog.GetManagedMunicipalities(municipality.Id, cancellationToken))[0];
    }
}
