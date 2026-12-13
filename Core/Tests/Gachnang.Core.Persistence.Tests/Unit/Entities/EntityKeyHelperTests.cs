using Gachnang.Core.Data;
using Gachnang.Core.Entities;
using StronglyTypedIds;

namespace Gachnang.Core.Unit.Entities;

#pragma warning disable MA0048 // File name must match type name - TestEntityId is used for testing purposes
[StronglyTypedId(Template.Int)]
internal readonly partial struct TestEntityIntId;
#pragma warning restore MA0048

/// <summary>Tests <see cref="EntityKeyHelper" />.</summary>
public class EntityKeyHelperTests
{
    /// <summary>
    ///     Tests the creation of EntityKeyMetadataEntry for an entity without a key, ensuring it is not recognized as an
    ///     entity type with id.
    /// </summary>
    [Fact(DisplayName = "CreateEntityKeyMetadata_EntityWithoutKey_ReturnsIsNotEntity")]
    public void CreateEntityKeyMetadata_EntityWithoutKey_ReturnsIsNotEntity()
    {
        // Arrange
        Type entityType = typeof(EntityWithoutKey);

        // Act
        EntityKeyHelper.EntityKeyMetadataEntry entityKeyMetadataEntry
            = EntityKeyHelper.CreateEntityKeyMetadata(entityType);

        // Assert
        Assert.NotNull(entityKeyMetadataEntry);
        Assert.False(entityKeyMetadataEntry.IsEntityType);
        Assert.Null(entityKeyMetadataEntry.EntityKeyType);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate);
    }

    /// <summary>
    ///     Tests the creation of entity key metadata for an entity with a guid key. Validates that the metadata is
    ///     correct.
    /// </summary>
    [Fact(DisplayName = "CreateEntityKeyMetadata_EntityWithGuidKey_MetadataWorks")]
    public void CreateEntityKeyMetadata_EntityWithGuidKey_MetadataWorks()
    {
        // Arrange
        Type entityType = typeof(EntityWithGuidKey);

        // Act
        EntityKeyHelper.EntityKeyMetadataEntry entityKeyMetadataEntry
            = EntityKeyHelper.CreateEntityKeyMetadata(entityType);

        // Assert
        Assert.NotNull(entityKeyMetadataEntry);
        Assert.True(entityKeyMetadataEntry.IsEntityType);
        Assert.Equal(typeof(Guid), entityKeyMetadataEntry.EntityKeyType);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate);
    }

    /// <summary>
    ///     Tests the creation of entity key metadata for an entity with a strongly typed guid key. Validates that the
    ///     metadata is correct and that the delegates work.
    /// </summary>
    [Fact(DisplayName = "CreateEntityKeyMetadata_EntityWithStronglyGuidKey_MetadataWorks")]
    public void CreateEntityKeyMetadata_EntityWithStronglyGuidKey_MetadataWorks()
    {
        // Arrange
        Type entityType = typeof(EntityWithStronglyGuidKey);

        // Act
        EntityKeyHelper.EntityKeyMetadataEntry entityKeyMetadataEntry
            = EntityKeyHelper.CreateEntityKeyMetadata(entityType);

        // Assert
        Assert.NotNull(entityKeyMetadataEntry);
        Assert.True(entityKeyMetadataEntry.IsEntityType);
        Assert.Equal(typeof(TestEntityId), entityKeyMetadataEntry.EntityKeyType);
        Assert.NotNull(entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate);
        Assert.NotNull(entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate);

        // Act
        Guid id = Guid.NewGuid();
        object idObject = entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate(id);

        // Assert
        Assert.IsAssignableFrom<TestEntityId>(idObject);
        Assert.Equal(id, entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate(idObject));
    }

    /// <summary>
    ///     Tests the creation of entity key metadata for an entity with an integer key. Validates that the metadata is
    ///     correct.
    /// </summary>
    [Fact(DisplayName = "CreateEntityKeyMetadata_EntityWithIntKey_MetadataWorks")]
    public void CreateEntityKeyMetadata_EntityWithIntKey_MetadataWorks()
    {
        // Arrange
        Type entityType = typeof(EntityWithIntKey);

        // Act
        EntityKeyHelper.EntityKeyMetadataEntry entityKeyMetadataEntry
            = EntityKeyHelper.CreateEntityKeyMetadata(entityType);

        // Assert
        Assert.NotNull(entityKeyMetadataEntry);
        Assert.True(entityKeyMetadataEntry.IsEntityType);
        Assert.Equal(typeof(int), entityKeyMetadataEntry.EntityKeyType);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate);
    }

    /// <summary>
    ///     Tests the creation of entity key metadata for an entity with a strongly typed int key. Validates that the
    ///     metadata is correct.
    /// </summary>
    [Fact(DisplayName = "CreateEntityKeyMetadata_EntityWithStronglyIntKey_MetadataWorks")]
    public void CreateEntityKeyMetadata_EntityWithStronglyIntKey_MetadataWorks()
    {
        // Arrange
        Type entityType = typeof(EntityWithStronglyIntKey);

        // Act
        EntityKeyHelper.EntityKeyMetadataEntry entityKeyMetadataEntry
            = EntityKeyHelper.CreateEntityKeyMetadata(entityType);

        // Assert
        Assert.NotNull(entityKeyMetadataEntry);
        Assert.True(entityKeyMetadataEntry.IsEntityType);
        Assert.Equal(typeof(TestEntityIntId), entityKeyMetadataEntry.EntityKeyType);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdGetValueDelegate);
        Assert.Null(entityKeyMetadataEntry.StronglyTypedIdConstructorDelegate);
    }

#pragma warning disable S2094 // remove empty class - Test class is used for testing purposes
    private sealed class EntityWithoutKey;
#pragma warning restore S2094

    private sealed class EntityWithGuidKey : IEntity<Guid>
    {
        /// <inheritdoc />
        public Guid Id { get; set; }
    }

    private sealed class EntityWithStronglyGuidKey : IEntity<TestEntityId>
    {
        /// <inheritdoc />
        public TestEntityId Id { get; set; }
    }

    private sealed class EntityWithIntKey : IEntity<int>
    {
        /// <inheritdoc />
        public int Id { get; set; }
    }

    private sealed class EntityWithStronglyIntKey : IEntity<TestEntityIntId>
    {
        /// <inheritdoc />
        public TestEntityIntId Id { get; set; }
    }
}
