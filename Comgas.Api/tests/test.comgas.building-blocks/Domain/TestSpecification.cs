namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestSpecification
{
    [TestMethod]
    [DataRow(4, true)]
    [DataRow(3, false)]
    public void IsSatisfiedByEvaluatesTheExpression(int candidate, bool expected)
    {
        Assert.AreEqual(expected, new IsEven().IsSatisfiedBy(candidate));
    }

    [TestMethod]
    public void IsSatisfiedByCompilesTheExpressionOnce()
    {
        var specification = new IsEven();

        specification.IsSatisfiedBy(2);
        specification.IsSatisfiedBy(3);

        Assert.AreEqual(1, specification.Evaluations);
    }

    [TestMethod]
    [DataRow(4, true)]
    [DataRow(-4, false)]
    [DataRow(3, false)]
    public void AndRequiresBothSpecifications(int candidate, bool expected)
    {
        Assert.AreEqual(expected, new IsEven().And(new IsPositive()).IsSatisfiedBy(candidate));
    }

    [TestMethod]
    [DataRow(-4, true)]
    [DataRow(3, true)]
    [DataRow(-3, false)]
    public void OrRequiresEitherSpecification(int candidate, bool expected)
    {
        Assert.AreEqual(expected, new IsEven().Or(new IsPositive()).IsSatisfiedBy(candidate));
    }

    [TestMethod]
    [DataRow(3, true)]
    [DataRow(4, false)]
    public void NotNegatesTheSpecification(int candidate, bool expected)
    {
        Assert.AreEqual(expected, new IsEven().Not().IsSatisfiedBy(candidate));
    }

    [TestMethod]
    public void CombinedExpressionKeepsInnerLambdaParameters()
    {
        var specification = new HasDivisorIn([3, 5]).And(new IsPositive());

        var matches = new[] { -9, 3, 7, 10, 15 }.AsQueryable().Where(specification.ToExpression()).ToArray();

        CollectionAssert.AreEqual(new[] { 3, 10, 15 }, matches);
    }

    [TestMethod]
    public void AndThrowsWhenOtherIsNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => new IsEven().And(null!));
    }

    [TestMethod]
    public void OrThrowsWhenOtherIsNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => new IsEven().Or(null!));
    }
}
