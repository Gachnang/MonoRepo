using Gachnang.Core.Data;
using Gachnang.Core.Entities;
using static Gachnang.Core.Entities.HasHistoryHelper;

namespace Gachnang.Core.Unit.Entities;

/// <summary>Tests <see cref="HasHistoryHelper" />.</summary>
public class HasHistoryHelperTests
{
    /// <summary>Tests the creation of <see cref="IHistoryEntry{TKey}" />.</summary>
    [Theory(DisplayName = "CreateHasHistoryMetadataEntry_SuccessfullyCases")]
    [InlineData(typeof(Guid), "HistoryEntryGuidTest")]
    [InlineData(typeof(int), "HistoryEntryIntTest")]
    [InlineData(typeof(long), "HistoryEntryLongTest")]
    [InlineData(typeof(TestEntityId), "HistoryEntryTestEntityIdTest")]
    public void CreateHasHistoryMetadataEntry_SuccessfullyCases(Type keyType, string typeName)
    {
        // Arrange
        HasHistoryMetadata hasHistoryMetadata = new();

        // Act
        HasHistoryMetadataEntry historyEntryType = CreateHasHistoryMetadataEntry(
            hasHistoryMetadata,
            typeof(IHasHistory<>),
            keyType,
            typeName);

        // Assert
        Assert.NotNull(historyEntryType);
        Assert.NotNull(historyEntryType.HistoryEntryType);
        Assert.Equal(typeName, historyEntryType.HistoryEntryType.Name);
    }

    /// <summary>Tests the creation of <see cref="IHistoryEntry{TKey}" /> with invalid types.</summary>
    [Theory(DisplayName = "CreateHasHistoryMetadataEntry_WrongfullyCases")]
    [InlineData(typeof(TestEntityIntId))]
    [InlineData(typeof(string))]
    [InlineData(typeof(HasHistoryHelperTests))]
    public void CreateHasHistoryMetadataEntry_WrongfullyCases(Type keyType)
    {
        // Arrange
        HasHistoryMetadata hasHistoryMetadata = new();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => CreateHasHistoryMetadataEntry(
            hasHistoryMetadata,
            typeof(IHasHistory<>),
            keyType,
            "FaultyType"));
    }
}
