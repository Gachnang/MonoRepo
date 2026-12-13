using Gachnang.Core.Entities;
using StronglyTypedIds;

namespace Gachnang.Core.StronglyTypedIds;

/// <summary>Defines the identifier of a <see cref="IHistoryEntry{TKey}" />.</summary>
[StronglyTypedId(Template.Guid)]
public readonly partial struct HistoryId;
