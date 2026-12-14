using System.Collections;
using Comgas.BuildingBlocks.Domain.Paging;

namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestPagedEnumerable
{
    [TestMethod]
    [DataRow(45, 20, 3)]
    [DataRow(40, 20, 2)]
    [DataRow(0, 20, 0)]
    [DataRow(1, 100, 1)]
    public void TotalPagesRoundsUp(int totalCount, int pageSize, int expected)
    {
        var page = new PagedEnumerable<int>([], 0, pageSize, totalCount);

        Assert.AreEqual(expected, page.TotalPages);
    }

    [TestMethod]
    public void ConstructorKeepsItemsAndPaging()
    {
        var page = new PagedEnumerable<string>(["a", "b"], 2, 20, 42);

        Assert.AreEqual(2, page.Count);
        Assert.AreEqual("b", page[1]);
        Assert.AreEqual(2, page.PageIndex);
        Assert.AreEqual(20, page.PageSize);
        Assert.AreEqual(42, page.TotalCount);
        CollectionAssert.AreEqual(new[] { "a", "b" }, page.ToArray());
    }

    [TestMethod]
    public void NonGenericEnumeratorReturnsTheItems()
    {
        IEnumerable page = new PagedEnumerable<int>([1, 2], 0, 20, 2);

        var items = new List<object>();
        foreach (var item in page)
        {
            items.Add(item);
        }

        CollectionAssert.AreEqual(new object[] { 1, 2 }, items);
    }

    [TestMethod]
    public void MapKeepsPagingAndTransformsItems()
    {
        var page = new PagedEnumerable<int>([1, 2], 1, 10, 12);

        var mapped = page.Map(number => $"#{number}");

        CollectionAssert.AreEqual(new[] { "#1", "#2" }, mapped.ToArray());
        Assert.AreEqual(1, mapped.PageIndex);
        Assert.AreEqual(10, mapped.PageSize);
        Assert.AreEqual(12, mapped.TotalCount);
    }

    [TestMethod]
    public void MapThrowsWhenMapIsNull()
    {
        var page = new PagedEnumerable<int>([], 0, 20, 0);

        Assert.ThrowsException<ArgumentNullException>(() => page.Map<string>(null!));
    }

    [TestMethod]
    public void ConstructorThrowsWhenItemsAreNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => new PagedEnumerable<int>(null!, 0, 20, 0));
    }

    [TestMethod]
    [DataRow(-1, 20, 0)]
    [DataRow(0, 0, 0)]
    [DataRow(0, 20, -1)]
    public void ConstructorThrowsWhenPagingIsOutOfRange(int pageIndex, int pageSize, int totalCount)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new PagedEnumerable<int>([], pageIndex, pageSize, totalCount));
    }

    [TestMethod]
    public void PagingFiltersStartAtFirstPageOfTwenty()
    {
        var filters = new SampleFilters();

        Assert.AreEqual(0, filters.PageIndex);
        Assert.AreEqual(20, filters.PageSize);
        Assert.IsNull(filters.SortBy);
        Assert.AreEqual(SortDirection.Ascending, filters.SortDirection);
    }
}
