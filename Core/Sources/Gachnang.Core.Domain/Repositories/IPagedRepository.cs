using Gachnang.Core.Pagination;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

namespace Gachnang.Core.Repositories;

/// <summary>Represents a repository that can page entities.</summary>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
public interface IPagedRepository<TEntity> : IPagedAndFilteredRepository<TEntity, PagedRequest>
    where TEntity : class;
