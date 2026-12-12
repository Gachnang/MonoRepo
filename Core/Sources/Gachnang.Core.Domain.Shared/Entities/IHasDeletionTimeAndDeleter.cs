namespace Gachnang.Core.Entities;

/// <summary>Represents entity with deletion information (who delete and when deleted).</summary>
public interface IHasDeletionTimeAndDeleter : IHasDeletionTime, IHasDeleter;
