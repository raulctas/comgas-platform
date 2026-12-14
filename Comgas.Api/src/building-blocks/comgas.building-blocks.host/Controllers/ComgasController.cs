using Comgas.BuildingBlocks.Application.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.BuildingBlocks.Host.Controllers;

/// <summary>
/// Base de los controllers. Las acciones solo construyen el command o la query y lo envían (API-01, PZ-01).
/// </summary>
[ApiController]
public abstract class ComgasController(ICommandSender commandSender, IQuerySender querySender) : ControllerBase
{
    protected ICommandSender CommandSender => commandSender;

    protected IQuerySender QuerySender => querySender;
}
