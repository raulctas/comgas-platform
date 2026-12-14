using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestEntity
{
    private static readonly DateTime At = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void ConstructorAssignsVersion7Id()
    {
        var entity = new SampleEntity();

        Assert.AreEqual(7, entity.Id.Version);
    }

    [TestMethod]
    public void ConstructorKeepsGivenId()
    {
        var id = Guid.CreateVersion7();

        var entity = new SampleEntity(id);

        Assert.AreEqual(id, entity.Id);
    }

    [TestMethod]
    public void ConstructorWithoutIdLeavesDefaultIdForMaterialization()
    {
        var entity = new MaterializedEntity();

        Assert.AreEqual(0, entity.Id);
    }

    [TestMethod]
    public void DeleteMarksEntityAsDeleted()
    {
        var entity = new SampleEntity();

        entity.Delete();

        Assert.IsTrue(entity.Deleted);
    }

    [TestMethod]
    public void DeleteThrowsWhenEntityCannotBeDeleted()
    {
        var entity = new UndeletableEntity();

        var exception = Assert.ThrowsException<ComgasException>(entity.Delete);

        Assert.AreEqual(ComgasErrorType.EntityCannotBeDeleted, exception.ErrorType);
        Assert.IsFalse(entity.Deleted);
    }

    [TestMethod]
    public void EqualsReturnsTrueWhenSameTypeAndId()
    {
        var id = Guid.CreateVersion7();

        Assert.AreEqual(new SampleEntity(id), new SampleEntity(id));
    }

    [TestMethod]
    public void EqualsReturnsFalseWhenIdDiffers()
    {
        Assert.AreNotEqual(new SampleEntity(), new SampleEntity());
    }

    [TestMethod]
    public void EqualsReturnsFalseWhenTypeDiffers()
    {
        var id = Guid.CreateVersion7();

        Assert.IsFalse(new SampleEntity(id).Equals(new OtherSampleEntity(id)));
    }

    [TestMethod]
    public void EqualsReturnsFalseWhenOtherIsNotAnEntity()
    {
        Assert.IsFalse(new SampleEntity().Equals("not an entity"));
        Assert.IsFalse(new SampleEntity().Equals(null));
    }

    [TestMethod]
    public void GetHashCodeIsEqualForEqualEntities()
    {
        var id = Guid.CreateVersion7();

        Assert.AreEqual(new SampleEntity(id).GetHashCode(), new SampleEntity(id).GetHashCode());
    }

    [TestMethod]
    public void MarkCreatedSetsCreationAudit()
    {
        var entity = new SampleEntity();
        var userId = Guid.CreateVersion7();

        ((IAuditableEntity)entity).MarkCreated(At, userId);

        Assert.AreEqual(At, entity.CreatedAt);
        Assert.AreEqual(userId, entity.CreatedBy);
    }

    [TestMethod]
    public void MarkUpdatedSetsUpdateAudit()
    {
        var entity = new SampleEntity();
        var userId = Guid.CreateVersion7();

        ((IAuditableEntity)entity).MarkUpdated(At, userId);

        Assert.AreEqual(At, entity.UpdatedAt);
        Assert.AreEqual(userId, entity.UpdatedBy);
    }

    [TestMethod]
    public void MarkDeletedSetsDeletionAudit()
    {
        var entity = new SampleEntity();

        ((IAuditableEntity)entity).MarkDeleted(At, null);

        Assert.IsTrue(entity.Deleted);
        Assert.AreEqual(At, entity.DeletedAt);
        Assert.IsNull(entity.DeletedBy);
    }
}
