using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Gachnang.Core.Common;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using PropertyBuilder = System.Reflection.Emit.PropertyBuilder;

// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Entities;

/// <summary>Provides helper methods for managing history metadata in a database context, including retrieving metadata.</summary>
public static class HasHistoryHelper
{
    private const string HistoryEntrySuffix = "HistoryEntry";
    private const string HistoryEntriesSuffix = "HistoryEntries";

    /// <summary>Gets the history entries for a specific entity type if available.</summary>
    /// <typeparam name="TEntity">The type of entity that has history tracking and implements <see cref="IHasHistory{TKey}" />.</typeparam>
    /// <typeparam name="TKey">The type of the identifier of the entity.</typeparam>
    /// <param name="dbContext">The database context that provides access to the database model and data.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the entity type does not have metadata for history entries and
    ///     is wrongly configured.
    /// </exception>
    private static IQueryable<IHistoryEntry<TKey>> SetHistoryEntries<TEntity, TKey>(
        this DbContext dbContext,
        IDbContextMetadata dbContextMetadata)
        where TEntity : class, IHasHistory<TKey> where TKey : struct, IEquatable<TKey>
    {
        if (dbContextMetadata.HasHistoryMetadataEntries.TryGetValue(
                typeof(TEntity),
                out IHasHistoryMetadataEntry? hasHistoryMetadataEntry))
        {
            object dbSet = hasHistoryMetadataEntry.DbSetDelegate.Invoke(dbContext);
            return ((IQueryable)dbSet).Cast<IHistoryEntry<TKey>>();
        }

        throw new InvalidOperationException(
            $"The entity type '{typeof(TEntity).Name}' does not have metadata for HistoryEntries: Make sure '{nameof(ConfigureHasHistory)}' got called on this entity");
    }

    /// <summary>Retrieves a list of history entries from the database asynchronously.</summary>
    /// <typeparam name="TEntity">Represents the type of the entity that has associated history entries.</typeparam>
    /// <typeparam name="TKey">Defines the type of the identifier used to uniquely identify the entity.</typeparam>
    /// <param name="dbContext">Provides access to the database context for querying history entries.</param>
    /// <param name="request">
    ///     The request containing the number of history entries to skip before starting to collect the
    ///     requested count.
    /// </param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel the operation.</param>
    public static Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesAsync<TEntity, TKey>(
        this GachnangDbContext dbContext,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IHasHistory<TKey> where TKey : struct, IEquatable<TKey>
    {
        return dbContext.GetHistoriesAsync<TEntity, TKey>(dbContext.DbContextMetadata, request, cancellationToken);
    }

    /// <summary>Retrieves a list of history entries from the database asynchronously.</summary>
    /// <typeparam name="TEntity">Represents the type of the entity that has associated history entries.</typeparam>
    /// <typeparam name="TKey">Defines the type of the identifier used to uniquely identify the entity.</typeparam>
    /// <param name="dbContext">Provides access to the database context for querying history entries.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    /// <param name="request">
    ///     The request containing the number of history entries to skip before starting to collect the
    ///     requested count.
    /// </param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel the operation.</param>
    public static Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesAsync<TEntity, TKey>(
        this DbContext dbContext,
        IDbContextMetadata dbContextMetadata,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IHasHistory<TKey> where TKey : struct, IEquatable<TKey>
    {
        cancellationToken.ThrowIfCancellationRequested();
        return dbContext
            .SetHistoryEntries<TEntity, TKey>(dbContextMetadata)
            .GetPagedResultDescendingAsync(static he => he.CreationTime, request, cancellationToken);
    }

    /// <summary>Retrieves a list of history entries from the database asynchronously.</summary>
    /// <typeparam name="TEntity">Represents the type of the entity that has associated history entries.</typeparam>
    /// <typeparam name="TKey">Defines the type of the identifier used to uniquely identify the entity.</typeparam>
    /// <param name="dbContext">Provides access to the database context for querying history entries.</param>
    /// <param name="entityId">Specifies the unique identifier of the entity for which history entries are being retrieved.</param>
    /// <param name="request">
    ///     The request containing the number of history entries to skip before starting to collect the
    ///     requested count.
    /// </param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel the operation.</param>
    public static Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesByIdAsync<TEntity, TKey>(
        this GachnangDbContext dbContext,
        TKey entityId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IHasHistory<TKey> where TKey : struct, IEquatable<TKey>
    {
        return dbContext.GetHistoriesByIdAsync<TEntity, TKey>(
            dbContext.DbContextMetadata,
            entityId,
            request,
            cancellationToken);
    }

    /// <summary>Retrieves a list of history entries from the database asynchronously.</summary>
    /// <typeparam name="TEntity">Represents the type of the entity that has associated history entries.</typeparam>
    /// <typeparam name="TKey">Defines the type of the identifier used to uniquely identify the entity.</typeparam>
    /// <param name="dbContext">Provides access to the database context for querying history entries.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    /// <param name="entityId">Specifies the unique identifier of the entity for which history entries are being retrieved.</param>
    /// <param name="request">
    ///     The request containing the number of history entries to skip before starting to collect the
    ///     requested count.
    /// </param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel the operation.</param>
    public static Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesByIdAsync<TEntity, TKey>(
        this DbContext dbContext,
        IDbContextMetadata dbContextMetadata,
        TKey entityId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IHasHistory<TKey> where TKey : struct, IEquatable<TKey>
    {
        cancellationToken.ThrowIfCancellationRequested();
        return dbContext
            .SetHistoryEntries<TEntity, TKey>(dbContextMetadata)
            .Where(he => he.EntityId.Equals(entityId))
            .GetPagedResultDescendingAsync(static he => he.CreationTime, request, cancellationToken);
    }

    /// <summary>Configures <see cref="IHasHistory{TKey}" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    /// <param name="modelBuilder">The builder being used to construct the model for the <see cref="DbContext" />.</param>
#pragma warning disable MA0051 // Method is too long. Reason: Configuration is not too complex and split up makes unreadable.
    internal static void ConfigureHasHistory(
#pragma warning restore MA0051
        this EntityTypeBuilder entityTypeBuilder,
        IDbContextMetadata dbContextMetadata,
        Type[] interfaces,
        ModelBuilder modelBuilder)
    {
        Type? entityInterface =
            interfaces.FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IHasHistory<>));

        if (entityInterface == null)
        {
            return;
        }

        // Create the type
        Type[] genericArguments = entityInterface.GetGenericArguments();
        Type keyType = genericArguments[0];

        HasHistoryMetadataEntry hasHistoryMetadataEntry = CreateHistoryMetadataEntry(
            entityTypeBuilder,
            dbContextMetadata,
            keyType,
            $"{entityTypeBuilder.Metadata.ClrType.Name}{HistoryEntrySuffix}");
        if (dbContextMetadata is DbContextMetadata metadata)
        {
            metadata.AddHasHistoryMetadataEntry(hasHistoryMetadataEntry);
        }
        else
        {
            throw new InvalidOperationException(
                $"Type of {nameof(IDbContextMetadata)} is not the expected {nameof(DbContextMetadata)}");
        }

        // Create the model
        string tableName = entityTypeBuilder.Metadata.GetTableName() ?? entityTypeBuilder.Metadata.ClrType.Name;
        string historyTableName = $"{tableName}{HistoryEntriesSuffix}";

        modelBuilder.Entity(
            hasHistoryMetadataEntry.HistoryEntryType,
            historyEntityBuilder =>
            {
                historyEntityBuilder.ToTable(historyTableName);
                historyEntityBuilder.ConfigureEntity(modelBuilder, dbContextMetadata);

                historyEntityBuilder
                    .Property(nameof(IHistoryEntry<Guid>.EntityId))
                    .HasColumnName(nameof(IHistoryEntry<Guid>.EntityId));
                historyEntityBuilder
                    .Property(nameof(IHistoryEntry<Guid>.TraceId))
                    .HasColumnName(nameof(IHistoryEntry<Guid>.TraceId))
                    .HasMaxLength(50);
                historyEntityBuilder
                    .Property(nameof(IHistoryEntry<Guid>.SpanId))
                    .HasColumnName(nameof(IHistoryEntry<Guid>.SpanId))
                    .HasMaxLength(50);
                historyEntityBuilder
                    .Property(nameof(IHistoryEntry<Guid>.ParentId))
                    .HasColumnName(nameof(IHistoryEntry<Guid>.ParentId))
                    .HasMaxLength(100);
                historyEntityBuilder
                    .Property(nameof(IHistoryEntry<Guid>.PreviousValues))
                    .HasColumnName(nameof(IHistoryEntry<Guid>.PreviousValues));

                historyEntityBuilder.ConfigureStronglyTypedIds();
            });

        // Configure the relationship
        entityTypeBuilder
            .HasMany(hasHistoryMetadataEntry.HistoryEntryType)
            .WithOne()
            .HasForeignKey(nameof(IHistoryEntry<Guid>.EntityId))
            .HasPrincipalKey(nameof(IEntity<Guid>.Id))
            .OnDelete(DeleteBehavior.Cascade);
    }

    /// <summary>Creates Metadata and a dynamic type that represents a history entry for a specified entity interface.</summary>
    private static HasHistoryMetadataEntry CreateHistoryMetadataEntry(
        EntityTypeBuilder entityTypeBuilder,
        IDbContextMetadata dbContextMetadata,
        Type keyType,
        string typeName)
    {
        return CreateHasHistoryMetadataEntry(
            dbContextMetadata.HasHistoryMetadata,
            entityTypeBuilder.Metadata.ClrType,
            keyType,
            typeName);
    }

    /// <summary>Creates a history metadata entry using provided metadata and type information.</summary>
    /// <param name="hasHistoryMetadata">Specifies the metadata related to history tracking.</param>
    /// <param name="hasHistoryType">
    ///     Indicates the type associated with the history entry who implements
    ///     <see cref="IHasHistory{TKey}" />.
    /// </param>
    /// <param name="keyType">Defines the type of the key used in the history entry.</param>
    /// <param name="typeName">Represents the name of the type for the history entry.</param>
    internal static HasHistoryMetadataEntry CreateHasHistoryMetadataEntry(
        IHasHistoryMetadata hasHistoryMetadata,
        Type hasHistoryType,
        Type keyType,
        string typeName)
    {
        // guards
        if (!keyType.IsPublic)
        {
            throw new ArgumentException(
                $"""
                 The type '{keyType.FullName}' is inaccessible, the type must be public.
                 The generation of '{typeName}' got triggered because the entity '{hasHistoryType.FullName}' implements 'IHasHistory<TKey>' and the type '{keyType.FullName}' is used as key type.
                 """,
                nameof(keyType));
        }

        if (!keyType.IsValueType)
        {
            throw new ArgumentException(
                $"""
                 The type '{keyType.FullName}' is not a value type.
                 The generation of '{typeName}' got triggered because the entity '{hasHistoryType.FullName}' implements 'IHasHistory<TKey>' and the type '{keyType.FullName}' is used as key type.
                 """,
                nameof(keyType));
        }

        if (!keyType.GetInterfaces().Any(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEquatable<>)))
        {
            throw new ArgumentException(
                $"""
                 The type '{keyType.FullName}' does not implement 'IEquatable<T>'.
                 The generation of '{typeName}' got triggered because the entity '{hasHistoryType.FullName}' implements 'IHasHistory<TKey>' and the type '{keyType.FullName}' is used as key type.
                 """,
                nameof(keyType));
        }

        // lock for thread safety, so that only one type gets created for each entity type when multiple DbContext instances are used concurrently and OnModelCreating gets called multiple times
        // Normally not in production, but can happen in tests when using the same DbContext type with multiple instances and parallel execution of tests
        lock (hasHistoryMetadata)
        {
            // create history entry type
            Type historyEntryType = CreateHistoryEntryType(hasHistoryMetadata, keyType, typeName);

            // create delegates
            Func<object, string?, string?, string?, string?, object> constructorDelegate =
                CreateConstructorDelegate(historyEntryType, keyType);
            Func<DbContext, IQueryable> dbSetDelegate = CreateDbSetDelegate(historyEntryType);

            // create metadata entry
            return new(hasHistoryType, historyEntryType, constructorDelegate, dbSetDelegate);
        }
    }

    /// <summary>
    ///     Creates a dynamic type that represents a history entry for a specified entity interface.
    ///     <para>
    ///         We create the type dynamically to avoid having to create a new class <see cref="IHistoryEntry{TKey}" /> for
    ///         each entity that implements the <see cref="IHasHistory{TKey}" /> interface.
    ///     </para>
    ///     <para>
    ///         Adding a generic class only works if the generic type is only added once. If the generic type is added
    ///         multiple times, the <see cref="DbContext" /> will throw an exception because per type only one
    ///         <see cref="DbSet{TEntity}" /> can exist: "... cannot be added to the model because an entity type with the same
    ///         name already exists"
    ///     </para>
    ///     <para>
    ///         In performance benchmarks, the dynamic type creation is 3 percent slower than a generic class. There is no
    ///         known security risk with dynamic type creation and best practices are followed (Testing, caching of type and
    ///         Limit Scope). The type is sealed and only used internally for history tracking and entity framework.
    ///     </para>
    ///     <para>
    ///         This approach has also a side effect that the history entries are not directly visible in the database
    ///         context and the type is a bit hidden from the developer. This is a good thing because the history entries are
    ///         only used internally and should not be accessed directly and manipulated.
    ///     </para>
    /// </summary>
    private static Type CreateHistoryEntryType(IHasHistoryMetadata hasHistoryMetadata, Type keyType, string typeName)
    {
        // Return cached type if already created (e.g. when OnModelCreating is called multiple times across DbContext instances)
        if (hasHistoryMetadata is HasHistoryMetadata hasHistoryMetadataImpl &&
            hasHistoryMetadataImpl.CreatedTypes.TryGetValue(typeName, out Type? cachedType))
        {
            return cachedType;
        }

        // Define a new type that implements IHistoryEntry<TKey>
        TypeBuilder typeBuilder = hasHistoryMetadata.ModuleBuilder.DefineType(
            typeName,
            TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed,
            null,
            [typeof(IHistoryEntry<>).MakeGenericType(keyType)]);

        // Define properties
        DefineProperty(typeBuilder, nameof(IEntity<HistoryId>.Id), typeof(HistoryId));

        FieldBuilder entityIdField = DefineProperty(typeBuilder, nameof(IHistoryEntry<Guid>.EntityId), keyType);
        FieldBuilder traceIdField = DefineProperty(typeBuilder, nameof(IHistoryEntry<Guid>.TraceId), typeof(string));
        FieldBuilder spanIdField = DefineProperty(typeBuilder, nameof(IHistoryEntry<Guid>.SpanId), typeof(string));
        FieldBuilder parentIdField = DefineProperty(typeBuilder, nameof(IHistoryEntry<Guid>.ParentId), typeof(string));
        FieldBuilder previousValuesField = DefineProperty(
            typeBuilder,
            nameof(IHistoryEntry<Guid>.PreviousValues),
            typeof(string));

        DefineProperty(typeBuilder, nameof(IHasCreationTime.CreationTime), typeof(DateTimeOffset));
        DefineProperty(typeBuilder, nameof(IHasCreator.CreatorId), typeof(UserId?));

        // Define constructor
        DefineConstructor(typeBuilder, entityIdField, traceIdField, spanIdField, parentIdField, previousValuesField);

        // create type
        Type createdType = typeBuilder.CreateType();

        // cache the created type
        if (hasHistoryMetadata is HasHistoryMetadata cacheTarget)
        {
            cacheTarget.CreatedTypes.TryAdd(typeName, createdType);
        }

        return createdType;
    }

    /// <summary>Defines a property with getter and setter methods in a specified type.</summary>
    private static FieldBuilder DefineProperty(TypeBuilder typeBuilder, string propertyName, Type propertyType)
    {
        FieldBuilder fieldBuilder = typeBuilder.DefineField(
            $"_{propertyName.ToLower(CultureInfo.InvariantCulture)}",
            propertyType,
            FieldAttributes.Private);

        PropertyBuilder propertyBuilder = typeBuilder.DefineProperty(
            propertyName,
            PropertyAttributes.HasDefault,
            propertyType,
            null);

        MethodBuilder getMethodBuilder = typeBuilder.DefineMethod(
            $"get_{propertyName}",
            MethodAttributes.Public |
            MethodAttributes.SpecialName |
            MethodAttributes.HideBySig |
            MethodAttributes.Virtual,
            propertyType,
            Type.EmptyTypes);

        ILGenerator getIl = getMethodBuilder.GetILGenerator();
        getIl.Emit(OpCodes.Ldarg_0);
        getIl.Emit(OpCodes.Ldfld, fieldBuilder);
        getIl.Emit(OpCodes.Ret);

        MethodBuilder setMethodBuilder = typeBuilder.DefineMethod(
            $"set_{propertyName}",
            MethodAttributes.Public |
            MethodAttributes.SpecialName |
            MethodAttributes.HideBySig |
            MethodAttributes.Virtual,
            null,
            [propertyType]);

        ILGenerator setIl = setMethodBuilder.GetILGenerator();
        setIl.Emit(OpCodes.Ldarg_0);
        setIl.Emit(OpCodes.Ldarg_1);
        setIl.Emit(OpCodes.Stfld, fieldBuilder);
        setIl.Emit(OpCodes.Ret);

        propertyBuilder.SetGetMethod(getMethodBuilder);
        propertyBuilder.SetSetMethod(setMethodBuilder);

        return fieldBuilder;
    }

    /// <summary>Defines both an empty constructor and a parameterized constructor for the dynamic historyEntry type.</summary>
    private static void DefineConstructor(
        TypeBuilder typeBuilder,
        FieldBuilder entityIdField,
        FieldBuilder traceIdField,
        FieldBuilder spanIdField,
        FieldBuilder parentIdField,
        FieldBuilder previousValuesField)
    {
        // empty constructor
        ConstructorBuilder emptyConstructorBuilder = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            Type.EmptyTypes);

        ILGenerator emptyIl = emptyConstructorBuilder.GetILGenerator();
        emptyIl.Emit(OpCodes.Ret);

        // parameterized constructor
        ConstructorBuilder constructorBuilder = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            [
                entityIdField.FieldType,
                traceIdField.FieldType,
                spanIdField.FieldType,
                parentIdField.FieldType,
                previousValuesField.FieldType,
            ]);

        ILGenerator il = constructorBuilder.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld, entityIdField);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Stfld, traceIdField);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_3);
        il.Emit(OpCodes.Stfld, spanIdField);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_S, 4);
        il.Emit(OpCodes.Stfld, parentIdField);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_S, 5);
        il.Emit(OpCodes.Stfld, previousValuesField);
        il.Emit(OpCodes.Ret);
    }

    /// <summary>Creates a delegate for the constructor of the dynamic type.</summary>
    private static Func<object, string?, string?, string?, string?, object> CreateConstructorDelegate(
        Type historyEntryType,
        Type keyType)
    {
        ConstructorInfo constructorInfo = historyEntryType.GetConstructor(
                                          [
                                              keyType, typeof(string), typeof(string), typeof(string), typeof(string),
                                          ]) ??
                                          throw new UnreachableException("Just created constructor not found");

        ParameterExpression paramEntityId = Expression.Parameter(typeof(object), "entityId");
        UnaryExpression entityIdCast = Expression.Convert(paramEntityId, keyType);
        ParameterExpression paramTraceId = Expression.Parameter(typeof(string), "traceId");
        ParameterExpression paramSpanId = Expression.Parameter(typeof(string), "spanId");
        ParameterExpression paramParentId = Expression.Parameter(typeof(string), "parentId");
        ParameterExpression paramPreviousValues = Expression.Parameter(typeof(string), "previousValues");

        NewExpression newExp = Expression.New(
            constructorInfo,
            entityIdCast,
            paramTraceId,
            paramSpanId,
            paramParentId,
            paramPreviousValues);
        Expression<Func<object, string?, string?, string?, string?, object>> constructorLambda =
            Expression.Lambda<Func<object, string?, string?, string?, string?, object>>(
                newExp,
                paramEntityId,
                paramTraceId,
                paramSpanId,
                paramParentId,
                paramPreviousValues);

        return constructorLambda.Compile();
    }

    /// <summary>Creates a delegate that returns a queryable collection from a specified type in the database context.</summary>
    private static Func<DbContext, IQueryable> CreateDbSetDelegate(Type historyEntryType)
    {
        MethodInfo dbSetMethod = (typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes) ??
                                  throw new UnreachableException("Method 'Set<T>' not found on 'DbContext'"))
            .MakeGenericMethod(historyEntryType);

        ParameterExpression paramDbContext = Expression.Parameter(typeof(DbContext), "dbContext");
        MethodCallExpression callExp = Expression.Call(paramDbContext, dbSetMethod);
        UnaryExpression castExp = Expression.Convert(callExp, typeof(IQueryable));
        Expression<Func<DbContext, IQueryable>> dbSetLambda =
            Expression.Lambda<Func<DbContext, IQueryable>>(castExp, paramDbContext);

        return dbSetLambda.Compile();
    }

    /// <summary>
    ///     Represents metadata for entities with history tracking, including types and constructor for a specific history
    ///     entry.
    /// </summary>
    public sealed class HasHistoryMetadataEntry : IHasHistoryMetadataEntry
    {
        private static readonly JsonSerializerOptions JsonSerializerOptions = new()
        {
            PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true, WriteIndented = false,
        };

        internal HasHistoryMetadataEntry(
            Type hasHistoryType,
            Type historyEntryType,
            Func<object, string?, string?, string?, string?, object> constructorDelegate,
            Func<DbContext, IQueryable> dbSetDelegate)
        {
            EntityType = hasHistoryType;
            HistoryEntryType = historyEntryType;
            ConstructorDelegate = constructorDelegate;
            DbSetDelegate = dbSetDelegate;
        }

        /// <summary>Gets the delegate to the constructor of the <see cref="HistoryEntryType" />.</summary>
        private Func<object, string?, string?, string?, string?, object> ConstructorDelegate { get; }

        /// <summary>
        ///     Gets the delegate to create a <see cref="DbSet{TEntity}" /> for the <see cref="HistoryEntryType" /> as
        ///     <see cref="IQueryable" />.
        /// </summary>
        public Func<DbContext, IQueryable> DbSetDelegate { get; }

        /// <summary>Gets the type of entity that is decorated with <see cref="IHasHistory{TKey}" />.</summary>
        // ReSharper disable once UnusedAutoPropertyAccessor.Global Reason: Core-Library
        public Type EntityType { get; }

        /// <summary>
        ///     Gets the type of entity that implements the <see cref="IHistoryEntry{TKey}" /> entry for the
        ///     <see cref="EntityType" />.
        /// </summary>
        public Type HistoryEntryType { get; }

#pragma warning disable CS1574, CS1584, CS1581, CS1580 // XML comment has cref attribute 'GachnangDbContext{TDatabaseFilters, TDatabaseTriggers}.ApplyDatabaseTriggersBeforeSave()' that could not be resolved because it's protected
        /// <summary>
        ///     Creates a history entry for a given entity based on its current state and activity information.
        ///     <para>
        ///         The trigger <see cref="GachnangDbContext{TDatabaseFilters, TDatabaseTriggers}.ApplyDatabaseTriggersBeforeSave()" />
        ///         must be called before saving changes to the database.
        ///     </para>
        /// </summary>
        /// <param name="entityEntry">Represents the entity for which a history entry is being created.</param>
        /// <param name="activityState">Contains contextual information about the activity related to the entity modification.</param>
        /// <returns>Returns the newly created history entry for the specified entity.</returns>
#pragma warning restore CS1574, CS1584, CS1581, CS1580
        public EntityEntry CreateHistoryEntry(EntityEntry entityEntry, IActivityState activityState)
        {
            object entityId = entityEntry.Property(nameof(IEntity<Guid>.Id)).CurrentValue!;

            Dictionary<string, object?>? previousValues = entityEntry.State != EntityState.Modified
                ? null
                : entityEntry
                    .Properties
                    // Only add properties that are either marked with ValueGenerated.OnUpdate (Will be changed on Database) or are modified based on value
                    .Where(p => (p.Metadata.ValueGenerated & ValueGenerated.OnUpdate) == ValueGenerated.OnUpdate ||
                                p.GetIsModifiedBasedOnValue())
                    .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue, StringComparer.OrdinalIgnoreCase);

            return entityEntry.Context.Add(
                CreateHistoryEntry(
                    entityId,
                    activityState.TraceId,
                    activityState.SpanId,
                    activityState.ParentId,
                    previousValues == null ? null : JsonSerializer.Serialize(previousValues, JsonSerializerOptions)));
        }

        /// <summary>Creates a history entry using the provided parameters.</summary>
        /// <param name="entityId">
        ///     Identifies the specific entity for which the history entry is being created:
        ///     <see cref="IHistoryEntry{TKey}.EntityId" />.
        /// </param>
        /// <param name="traceId">The trace-part identifier of the activity: <see cref="IHistoryEntry{TKey}.TraceId" />.</param>
        /// <param name="spanId">The span-part identifier of the activity: <see cref="IHistoryEntry{TKey}.SpanId" />.</param>
        /// <param name="parentId">The parent-part identifier of the activity: <see cref="IHistoryEntry{TKey}.ParentId" />.</param>
        /// <param name="previousValues">
        ///     Contains the values before the current state of the entity in JSON:
        ///     <see cref="IHistoryEntry{TKey}.PreviousValues" />.
        /// </param>
        /// <exception cref="ArgumentException">
        ///     Wrong type of <paramref name="entityId" />. Use the <see cref="IEntity{TKey}.Id" />
        ///     of <see cref="EntityType" />!
        /// </exception>
        private object CreateHistoryEntry(
            object entityId,
            string? traceId,
            string? spanId,
            string? parentId,
            string? previousValues)
        {
            return ConstructorDelegate(entityId, traceId, spanId, parentId, previousValues);
        }
    }

    /// <summary>Represents metadata for entities with history tracking.</summary>
    public sealed class HasHistoryMetadata : IHasHistoryMetadata
    {
        internal readonly ConcurrentDictionary<string, Type> CreatedTypes = new(StringComparer.Ordinal);

        /// <summary>Initializes a new instance of the <see cref="HasHistoryMetadata" /> class.</summary>
        internal HasHistoryMetadata()
        {
            AssemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
                new("DynamicHistoryAssembly"),
                AssemblyBuilderAccess.Run);

            ModuleBuilder = AssemblyBuilder.DefineDynamicModule("MainModule");
        }

        /// <summary>Gets the <see cref="ModuleBuilder" /> where all the dynamic types are created.</summary>
        public ModuleBuilder ModuleBuilder { get; }

        /// <summary>Provides access to the assembly builder used to create dynamic assemblies.</summary>
        public AssemblyBuilder AssemblyBuilder { get; }
    }
}