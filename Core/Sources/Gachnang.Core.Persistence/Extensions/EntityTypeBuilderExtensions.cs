using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Gachnang.Core.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Localization;
using PropertyBuilder = Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Extension methods for <see cref="EntityTypeBuilder" />.</summary>
public static class EntityTypeBuilderExtensions
{
    /// <summary>
    ///     Configure the entity based on the interfaces it implements.
    ///     <para>
    ///         Make sure to call <see cref="RelationalEntityTypeBuilderExtensions.ToTable(EntityTypeBuilder, string?)" />
    ///         before calling this method. Some configurations using the set table name to add new entities and tables to the
    ///         database.
    ///     </para>
    /// </summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" /> of the entity to configure.</param>
    /// <param name="modelBuilder">The builder being used to construct the model for the <see cref="DbContext" />.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    public static EntityTypeBuilder ConfigureEntity(
        this EntityTypeBuilder entityTypeBuilder,
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata)
    {
        Type[] entityInterface = entityTypeBuilder.Metadata.ClrType.GetInterfaces();

        entityTypeBuilder.ConfigureEntityKey(dbContextMetadata);

        entityTypeBuilder.ConfigureHasConcurrencyToken(entityInterface);
        entityTypeBuilder.ConfigureHasCreationTime(entityInterface);
        entityTypeBuilder.ConfigureHasCreator(entityInterface);
        entityTypeBuilder.ConfigureHasLastModificationTime(entityInterface);
        entityTypeBuilder.ConfigureHasLastModifier(entityInterface);
        entityTypeBuilder.ConfigureSoftDelete(entityInterface);
        entityTypeBuilder.ConfigureHasDeletionTime(entityInterface);
        entityTypeBuilder.ConfigureHasDeleter(entityInterface);
        entityTypeBuilder.ConfigureOwnedByTenant(entityInterface);
        entityTypeBuilder.ConfigureOwnedByUser(entityInterface);
        entityTypeBuilder.ConfigureObjectTranslation(entityInterface);

        entityTypeBuilder.ConfigureHasHistory(dbContextMetadata, entityInterface, modelBuilder);

        return entityTypeBuilder;
    }

    /// <summary>Configures <see cref="IEntity{TKey}" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="dbContextMetadata">The metadata of the database context to retrieve metadata from.</param>
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification =
            "Only 4 lines over the limit of 60; handles entity key configuration with strongly-typed ID detection which requires conditional logic.")]
    private static void ConfigureEntityKey(
        this EntityTypeBuilder entityTypeBuilder,
        IDbContextMetadata dbContextMetadata)
    {
        if (!dbContextMetadata.EntityKeyMetadataEntries.TryGetValue(
                entityTypeBuilder.Metadata.ClrType,
                out IEntityKeyMetadataEntry? entityKeyMetadataEntry))
        {
            entityKeyMetadataEntry = EntityKeyHelper.CreateEntityKeyMetadata(entityTypeBuilder.Metadata.ClrType);
            if (entityKeyMetadataEntry.IsEntityType)
            {
                if (dbContextMetadata is DbContextMetadata contextMetadata)
                {
                    contextMetadata.AddEntityKeyMetadataEntry(entityKeyMetadataEntry);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Type of {nameof(IDbContextMetadata)} is not the expected {nameof(DbContextMetadata)}");
                }
            }
            else
            {
                return;
            }
        }

        // Configure the key
        entityTypeBuilder.HasKey(nameof(IEntity<Guid>.Id));

        PropertyBuilder propertyBuilder = entityTypeBuilder
            .Property(nameof(IEntity<Guid>.Id))
            .HasColumnName(nameof(IEntity<Guid>.Id))
            .ValueGeneratedOnAdd();

        // sql default value for Guid
        const string sql = "NEWSEQUENTIALID()";
        // TODO: Remove DOTNET10_OR_GREATER
#if DOTNET10_OR_GREATER
        string constraintName = $"DF_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(IEntity<Guid>.Id)}";
#endif

        // Check if the entity has a strongly typed id
        PropertyInfo? valueProperty = entityKeyMetadataEntry.EntityKeyType?.GetProperty("Value");
        if (valueProperty != null)
        {
            propertyBuilder.HasStronglyTypedIdConversion(entityKeyMetadataEntry.EntityKeyType!, valueProperty);

            if (valueProperty.PropertyType == typeof(Guid))
            {
                propertyBuilder.HasDefaultValueSql(
                    sql
#if DOTNET10_OR_GREATER
, constraintName
#endif
                );
            }
        }
        else if (entityKeyMetadataEntry.EntityKeyType == typeof(Guid))
        {
            propertyBuilder.HasDefaultValueSql(
                sql
#if DOTNET10_OR_GREATER
, constraintName
#endif
            );
        }
    }

    /// <summary>Configures <see cref="IHasConcurrencyToken" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasConcurrencyToken(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasConcurrencyToken)))
        {
            entityTypeBuilder
                .Property(nameof(IHasConcurrencyToken.ConcurrencyToken))
                .HasColumnName(nameof(IHasConcurrencyToken.ConcurrencyToken))
                .IsRequired()
                .IsConcurrencyToken()
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql(ConcurrencyTokenBigIntInterceptor.GenerateDbValue);

            entityTypeBuilder
                .HasIndex(nameof(IHasConcurrencyToken.ConcurrencyToken))
                .HasDatabaseName(
                    $"IX_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(IHasConcurrencyToken.ConcurrencyToken)}");
        }
    }

    /// <summary>Configures <see cref="IHasCreationTime" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasCreationTime(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasCreationTime)))
        {
            entityTypeBuilder
                .Property(nameof(IHasCreationTime.CreationTime))
                .HasColumnName(nameof(IHasCreationTime.CreationTime))
                .IsRequired();
        }
    }

    /// <summary>Configures <see cref="IHasLastModificationTime" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasLastModificationTime(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasLastModificationTime)))
        {
            entityTypeBuilder
                .Property(nameof(IHasLastModificationTime.LastModificationTime))
                .HasColumnName(nameof(IHasLastModificationTime.LastModificationTime));
        }
    }

    /// <summary>Configures <see cref="ISoftDelete" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureSoftDelete(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(ISoftDelete)))
        {
            entityTypeBuilder
                .Property(nameof(ISoftDelete.IsDeleted))
                .HasColumnName(nameof(ISoftDelete.IsDeleted))
                .IsRequired();

            entityTypeBuilder
                .HasIndex(nameof(ISoftDelete.IsDeleted))
                .HasDatabaseName($"IX_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(ISoftDelete.IsDeleted)}");
        }
    }

    /// <summary>Configures <see cref="IHasDeletionTime" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasDeletionTime(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasDeletionTime)))
        {
            entityTypeBuilder
                .Property(nameof(IHasDeletionTime.DeletionTime))
                .HasColumnName(nameof(IHasDeletionTime.DeletionTime));
        }
    }

    /// <summary>Configures all defined properties which are strongly typed id.
    ///     <para>Calls <see cref="HasStronglyTypedIdConversion(PropertyBuilder, Type, PropertyInfo)" /> for each property.</para>
    /// </summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    public static void ConfigureStronglyTypedIds(this EntityTypeBuilder entityTypeBuilder)
    {
        entityTypeBuilder
            .Metadata.GetProperties()
            .Select(property => (Property: property,
                BaseProperty: Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType,
                ValueProperty: (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType).GetProperty("Value")))
            .Where(x => x.ValueProperty != null)
            .ToList()
            .ForEach(x =>
                entityTypeBuilder
                    .Property(x.Property.ClrType, x.Property.Name)
                    .HasStronglyTypedIdConversion(x.BaseProperty, x.ValueProperty!));
    }

    /// <summary>Configures the property so that the value is converted to and from the strongly typed id.</summary>
    /// <param name="propertyBuilder">The <see cref="PropertyBuilder" />.</param>
    public static PropertyBuilder HasStronglyTypedIdConversion(this PropertyBuilder propertyBuilder)
    {
        Type type = Nullable.GetUnderlyingType(propertyBuilder.Metadata.ClrType) ?? propertyBuilder.Metadata.ClrType;

        PropertyInfo valueProperty = type.GetProperty("Value") ??
                                     throw new InvalidOperationException(
                                         $"Property \"Value\" not found on \"{type.FullName ?? type.Name}\": {nameof(HasStronglyTypedIdConversion)} needs to be applied on a StronglyTypedId");

        return propertyBuilder.HasStronglyTypedIdConversion(type, valueProperty);
    }

    /// <summary>Configures the property so that the value is converted to and from the strongly typed id.</summary>
    /// <param name="propertyBuilder">The <see cref="PropertyBuilder" />.</param>
    /// <param name="clrType">The <see cref="Type" /> of the ClrType which must be a StronglyTypedId.</param>
    /// <param name="valueProperty">The <see cref="PropertyInfo" /> pointing to the property "Value" of the ClrType.</param>
    private static PropertyBuilder HasStronglyTypedIdConversion(
        this PropertyBuilder propertyBuilder,
        Type clrType,
        PropertyInfo valueProperty)
    {
        // create convertToProviderExpression
        ParameterExpression toParameter = Expression.Parameter(clrType);
        MemberExpression memberExpression = Expression.Property(toParameter, valueProperty);
        LambdaExpression convertToProviderExpression = Expression.Lambda(memberExpression, toParameter);

        // create convertFromProviderExpression
        ParameterExpression fromParameter = Expression.Parameter(valueProperty.PropertyType);
        NewExpression newExpression = Expression.New(
            clrType.GetConstructor([valueProperty.PropertyType]) ??
            throw new InvalidOperationException($"Constructor for \"{clrType.FullName}\" not found!"),
            fromParameter);
        LambdaExpression convertFromProviderExpression = Expression.Lambda(newExpression, fromParameter);

        // create valueConverter
        ConstructorInfo constructor = typeof(ValueConverter<,>)
                                          .MakeGenericType(clrType, valueProperty.PropertyType)
                                          .GetConstructor(
                                          [
                                              convertToProviderExpression.GetType(),
                                              convertFromProviderExpression.GetType(),
                                              typeof(ConverterMappingHints),
                                          ]) ??
                                      throw new InvalidOperationException(
                                          $"Constructor for \"{typeof(ValueConverter<,>).FullName}\" not found!");

        ValueConverter valueConverter =
            (ValueConverter)constructor.Invoke([convertToProviderExpression, convertFromProviderExpression, null]);

        // apply valueConverter to property
        return propertyBuilder.HasConversion(valueConverter);
    }

    /// <summary>Configures <see cref="IHasCreator" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasCreator(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasCreator)))
        {
            entityTypeBuilder
                .Property(nameof(IHasCreator.CreatorId))
                .HasColumnName(nameof(IHasCreator.CreatorId))
                .HasStronglyTypedIdConversion();
        }
    }

    /// <summary>Configures <see cref="IHasLastModifier" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasLastModifier(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasLastModifier)))
        {
            entityTypeBuilder
                .Property(nameof(IHasLastModifier.LastModifierId))
                .HasColumnName(nameof(IHasLastModifier.LastModifierId))
                .HasStronglyTypedIdConversion();
        }
    }

    /// <summary>Configures <see cref="IHasDeleter" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureHasDeleter(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IHasDeleter)))
        {
            entityTypeBuilder
                .Property(nameof(IHasDeleter.DeleterId))
                .HasColumnName(nameof(IHasDeleter.DeleterId))
                .HasStronglyTypedIdConversion();
        }
    }

    /// <summary>Configures <see cref="IOwnedByTenant" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureOwnedByTenant(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IOwnedByTenant)))
        {
            entityTypeBuilder
                .Property(nameof(IOwnedByTenant.TenantId))
                .HasColumnName(nameof(IOwnedByTenant.TenantId))
                .HasStronglyTypedIdConversion();

            entityTypeBuilder
                .HasIndex(nameof(IOwnedByTenant.TenantId))
                .HasDatabaseName($"IX_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(IOwnedByTenant.TenantId)}");
        }
    }

    /// <summary>Configures <see cref="IOwnedByUser" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureOwnedByUser(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IOwnedByUser)))
        {
            entityTypeBuilder
                .Property(nameof(IOwnedByUser.UserId))
                .HasColumnName(nameof(IOwnedByUser.UserId))
                .HasStronglyTypedIdConversion();

            entityTypeBuilder
                .HasIndex(nameof(IOwnedByUser.UserId))
                .HasDatabaseName($"IX_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(IOwnedByUser.UserId)}");
        }
    }

    /// <summary>Configures <see cref="IObjectTranslation" />.</summary>
    /// <param name="entityTypeBuilder">The <see cref="EntityTypeBuilder" />.</param>
    /// <param name="interfaces">The <see cref="Type.GetInterfaces" /> of the entity to configure.</param>
    private static void ConfigureObjectTranslation(this EntityTypeBuilder entityTypeBuilder, Type[] interfaces)
    {
        if (interfaces.Any(x => x == typeof(IObjectTranslation)))
        {
            entityTypeBuilder
                .Property(nameof(IObjectTranslation.CultureCode))
                .HasColumnName(nameof(IObjectTranslation.CultureCode))
                .IsRequired()
                .HasMaxLength(LocalizationConsts.CultureCodeMaxLength)
                .HasStronglyTypedIdConversion();

            entityTypeBuilder
                .HasIndex(nameof(IObjectTranslation.CultureCode))
                .HasDatabaseName(
                    $"IX_{entityTypeBuilder.Metadata.GetTableName()}_{nameof(IObjectTranslation.CultureCode)}");
        }
    }
}