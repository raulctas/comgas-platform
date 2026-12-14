using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestPagedQuery
{
    [TestMethod]
    public void ValidateAcceptsMissingSortField()
    {
        var query = new SampleQuery();

        Assert.AreEqual(0, query.Validate(new ValidationContext(query)).Count());
        Assert.AreEqual("createdAt", query.EffectiveSortBy);
    }

    [TestMethod]
    public void ValidateAcceptsAllowedSortField()
    {
        var query = new SampleQuery { SortBy = "Name" };

        Assert.AreEqual(0, query.Validate(new ValidationContext(query)).Count());
        Assert.AreEqual("Name", query.EffectiveSortBy);
    }

    [TestMethod]
    public void ValidateRejectsUnknownSortField()
    {
        var query = new SampleQuery { SortBy = "nationalId" };

        var error = query.Validate(new ValidationContext(query)).Single();

        CollectionAssert.AreEqual(new[] { nameof(SampleQuery.SortBy) }, error.MemberNames.ToArray());
    }

    [TestMethod]
    [DataRow(0, 20, true)]
    [DataRow(-1, 20, false)]
    [DataRow(0, 0, false)]
    [DataRow(0, 101, false)]
    public void PagingIsValidatedByItsAttributes(int pageIndex, int pageSize, bool expected)
    {
        var query = new SampleQuery { PageIndex = pageIndex, PageSize = pageSize };

        var valid = Validator.TryValidateObject(query, new ValidationContext(query), [], validateAllProperties: true);

        Assert.AreEqual(expected, valid);
    }

    private sealed record SampleQuery : PagedQuery<string>
    {
        protected override IReadOnlySet<string> AllowedSortFields { get; } =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "name", "createdAt" };

        protected override string DefaultSortField => "createdAt";
    }
}
