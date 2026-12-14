using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestComgasController
{
    [TestMethod]
    public void ControllerExposesTheSenders()
    {
        var commandSender = Mock.Of<ICommandSender>();
        var querySender = Mock.Of<IQuerySender>();

        var controller = new SampleController(commandSender, querySender);

        Assert.AreSame(commandSender, controller.Commands);
        Assert.AreSame(querySender, controller.Queries);
    }

    private sealed class SampleController(ICommandSender commandSender, IQuerySender querySender)
        : ComgasController(commandSender, querySender)
    {
        public ICommandSender Commands => CommandSender;

        public IQuerySender Queries => QuerySender;
    }
}
