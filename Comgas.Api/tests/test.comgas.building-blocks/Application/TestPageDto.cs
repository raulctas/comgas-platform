using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestPageDto
{
    [TestMethod]
    [DataRow(45, 20, 3)]
    [DataRow(40, 20, 2)]
    [DataRow(0, 20, 0)]
    [DataRow(1, 100, 1)]
    public void TotalPagesRoundsUp(int totalCount, int pageSize, int expected) =>
        Assert.AreEqual(expected, new PageDto<int>(0, pageSize, totalCount, []).TotalPages);
}
