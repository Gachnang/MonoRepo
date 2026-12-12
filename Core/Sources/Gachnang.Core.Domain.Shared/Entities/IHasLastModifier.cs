using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents entity that may have a last modifier.</summary>
public interface IHasLastModifier
{
    /// <summary>Gets or sets identifier of the last modifier user.</summary>
    UserId? LastModifierId { get; set; }
}
