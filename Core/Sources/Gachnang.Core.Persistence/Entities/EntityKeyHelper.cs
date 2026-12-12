using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using Gachnang.Core.Common;
using Gachnang.Core.Contexts;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Gachnang.Core.Entities;

/// <summary>Provides helper methods for managing <see cref="IEntity{TKey}" /> metadata in a database context.</summary>
public static class EntityKeyHelper
{
    /// <summary>Creates metadata for an entity key based on the provided entity type.</summary>
    /// <param name="entityEntryType">Represents the type of the entity for which metadata is being created.</param>
    internal static EntityKeyMetadataEntry CreateEntityKeyMetadata(Type? entityEntryType)
    {
        Type? entityInterface = entityEntryType
            ?.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntity<>));
        if (entityInterface == null)
        {
            // not an IEntity<TKey>
            return new();
        }

        Type idType = entityInterface.GetGenericArguments()[0];
        PropertyInfo? stronglyTypedIdValue = idType.GetProperty("Value");
        if (stronglyTypedIdValue == null || stronglyTypedIdValue.PropertyType != typeof(Guid))
        {
            // not a strongly typed id with Guid value
            return new(idType);
        }

        ParameterExpression paramId = Expression.Parameter(typeof(object), "id");
        MemberExpression memberValue = Expression.Property(Expression.Convert(paramId, idType), stronglyTypedIdValue);
        Expression<Func<object, Guid>> idLambda = Expression.Lambda<Func<object, Guid>>(memberValue, paramId);

        ConstructorInfo? constructor
            = stronglyTypedIdValue.DeclaringType!.GetConstructor([stronglyTypedIdValue.PropertyType]);

        if (constructor == null)
        {
            // a strongly typed id with Guid value, but no constructor taking a Guid, should be unreachable
            return new(idType);
        }

        ParameterExpression paramValue = Expression.Parameter(typeof(Guid), "value");
        NewExpression newExp = Expression.New(constructor, paramValue);
        Expression<Func<Guid, object>> constructorLambda = Expression.Lambda<Func<Guid, object>>(
            Expression.Convert(newExp, typeof(object)),
            paramValue);

        // a strongly typed id with Guid value
        return new(idType, idLambda.Compile(), constructorLambda.Compile());
    }

    /// <summary>
    ///     Holds metadata for entity keys, indicating if it's an entity type and providing delegates for strongly typed
    ///     ID operations.
    /// </summary>
    internal sealed class EntityKeyMetadataEntry : IEntityKeyMetadataEntry
    {
        public EntityKeyMetadataEntry(Type? entityKeyType = null)
        {
            EntityKeyType = entityKeyType;
            IsEntityType = entityKeyType != null;
        }

        public EntityKeyMetadataEntry(
            Type? entityKeyType,
            Func<object, Guid>? stronglyTypedIdGetValueDelegate,
            Func<Guid, object>? stronglyTypedIdConstructorDelegate)
        {
            IsEntityType = true;
            EntityKeyType = entityKeyType;
            StronglyTypedIdGetValueDelegate = stronglyTypedIdGetValueDelegate;
            StronglyTypedIdConstructorDelegate = stronglyTypedIdConstructorDelegate;
        }

        /// <summary>Indicates whether the current type implements <see cref="IEntity{TKey}" />.</summary>
        [MemberNotNullWhen(true, nameof(EntityKeyType))]
        public bool IsEntityType { get; }

        /// <summary>Gets the type of the entity key.</summary>
        public Type? EntityKeyType { get; }

        /// <summary>
        ///     Delegate for retrieving a strongly typed ID as a Guid from an object. It can be null if
        ///     <see cref="IEntity{TKey}.Id" /> is not a strongly typed Guid.
        /// </summary>
        public Func<object, Guid>? StronglyTypedIdGetValueDelegate { get; }

        /// <summary>
        ///     Delegate for constructing a new strongly typed ID from a Guid. It can be null if
        ///     <see cref="IEntity{TKey}.Id" /> is not a strongly typed Guid.
        /// </summary>
        public Func<Guid, object>? StronglyTypedIdConstructorDelegate { get; }

        /// <summary>Applies a unique identifier to an entity if it is of a specific type and the identifier is currently empty.</summary>
        /// <param name="entityEntry">
        ///     Represents the entity whose identifier is being applied or modified based on its current
        ///     state.
        /// </param>
        /// <param name="guidGenerator">Generates a new unique identifier when needed for the entity.</param>
        public void ApplyEntityKey(EntityEntry entityEntry, IGuidGenerator guidGenerator)
        {
            // only when is IEntity<TKey>
            if (!IsEntityType)
            {
                return;
            }

            PropertyEntry property = entityEntry.Property(nameof(IEntity<Guid>.Id));
            if (StronglyTypedIdGetValueDelegate != null && StronglyTypedIdConstructorDelegate != null)
            {
                // id is stronglyTypedId
                if (StronglyTypedIdGetValueDelegate(property.CurrentValue!) != Guid.Empty)
                {
                    return;
                }

                // stronglyTypedId is based on Guid, set it when empty
                property.CurrentValue = StronglyTypedIdConstructorDelegate(guidGenerator.Create());
            }
            else if (property.CurrentValue is Guid guid && guid == Guid.Empty)
            {
                // id is guid, set it when empty
                property.CurrentValue = guidGenerator.Create();
            }
            // else id is not Guid or not StronglyTypedId based on Guid, do nothing
        }
    }
}
