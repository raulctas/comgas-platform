using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestExceptions
{
    [TestMethod]
    public void ComgasErrorTypeToStringReturnsCode()
    {
        Assert.AreEqual("EntityCannotBeDeleted", ComgasErrorType.EntityCannotBeDeleted.ToString());
        Assert.AreEqual(new ComgasErrorType("IdempotencyKeyReused"), ComgasErrorType.IdempotencyKeyReused);
    }

    [TestMethod]
    public void ComgasExceptionKeepsTypeMessageAndDetails()
    {
        var details = new Dictionary<string, object?> { ["max"] = 2 };

        var exception = new ComgasException(new ComgasErrorType("CylinderLimitExceeded"), "Too many cylinders.", details);

        Assert.AreEqual("CylinderLimitExceeded", exception.ErrorType.Code);
        Assert.AreEqual("Too many cylinders.", exception.Message);
        Assert.AreEqual(2, exception.Details["max"]);
    }

    [TestMethod]
    public void ComgasExceptionHasNoDetailsByDefault()
    {
        var exception = new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Cannot delete.");

        Assert.AreEqual(0, exception.Details.Count);
    }

    [TestMethod]
    public void NotFoundExceptionNamesEntityAndKey()
    {
        var exception = new NotFoundException("Contract", "CG-2027-000101-4");

        Assert.AreEqual("Contract", exception.EntityName);
        Assert.AreEqual("CG-2027-000101-4", exception.Key);
        Assert.AreEqual("Contract CG-2027-000101-4 was not found.", exception.Message);
    }

    [TestMethod]
    public void ConcurrentUpdateExceptionNamesEntityAndKey()
    {
        var exception = new ConcurrentUpdateException("Order", 7);

        Assert.AreEqual("Order", exception.EntityName);
        Assert.AreEqual(7, exception.Key);
        Assert.AreEqual("Order 7 was changed by someone else.", exception.Message);
    }

    [TestMethod]
    public void ForbiddenExceptionHasAGenericMessage()
    {
        Assert.AreEqual("The current user is not allowed to perform this action.", new ForbiddenException().Message);
    }

    [TestMethod]
    public void NotFoundAndConflictKeepTheirBusinessCode()
    {
        var notFound = new NotFoundException("Contract", "CG-1", new ComgasErrorType("ContractNotFound"));
        var conflict = new ConflictException(new ComgasErrorType("ContractNotActive"), "Suspended.");

        Assert.AreEqual("ContractNotFound", notFound.ErrorType!.Value.Code);
        Assert.IsNull(new NotFoundException("Order", 1).ErrorType);
        Assert.AreEqual("ContractNotActive", conflict.ErrorType.Code);
        Assert.AreEqual(0, conflict.Details.Count);
    }
}
