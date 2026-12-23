using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Municipios con servicio en el panel (solo administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class ManagedMunicipalitiesController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/municipalities")]
    public Task<IReadOnlyList<ManagedMunicipalityDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedMunicipalitiesQuery(), cancellationToken);

    [HttpPut("~/management/municipalities/{municipalityId:guid}/coverage")]
    public Task<ManagedMunicipalityDto> UpdateCoverage(Guid municipalityId, UpdateMunicipalityCoverageCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { MunicipalityId = municipalityId }, cancellationToken);
}
