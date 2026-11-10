using System.Diagnostics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Gachnang.Core.Extensions;

/// <summary>Provides extension methods for <see cref="DatabaseFacade" />.</summary>
public static class DatabaseFacadeExtensions
{
    /// <summary>
    ///     Compares the current database model with the model snapshot and returns the differences as migration
    ///     operations.
    /// </summary>
    /// <param name="databaseFacade">The <see cref="DatabaseFacade" /> instance representing the database context to analyze.</param>
    /// <returns>
    ///     A read-only list of <see cref="MigrationOperation" /> objects representing the differences between the current
    ///     database model and the model snapshot. The list will be empty if no differences are found.
    /// </returns>
    /// <exception cref="InvalidOperationException">Thrown if the model snapshot is not available in the migrations assembly.</exception>
    public static IReadOnlyList<MigrationOperation> GetModelDifferences(this DatabaseFacade databaseFacade)
    {
        IModelRuntimeInitializer modelRuntimeInitializer = databaseFacade.GetService<IModelRuntimeInitializer>();
        IMigrationsAssembly migrationsAssembly = databaseFacade.GetService<IMigrationsAssembly>();
        IDesignTimeModel designTimeModel = databaseFacade.GetService<IDesignTimeModel>();
        IMigrationsModelDiffer differ = databaseFacade.GetService<IMigrationsModelDiffer>();

        if (migrationsAssembly.ModelSnapshot == null)
        {
            throw new InvalidOperationException("Model snapshot is not available.");
        }

        return differ.GetDifferences(
            modelRuntimeInitializer.Initialize(migrationsAssembly.ModelSnapshot.Model).GetRelationalModel(),
            designTimeModel.Model.GetRelationalModel());
    }

    /// <summary>Generates a descriptive string representation of the specified <see cref="MigrationOperation" />.</summary>
    /// <param name="migrationOperation">The migration operation to describe. Cannot be <see langword="null" />.</param>
    public static string ToDescription(this MigrationOperation migrationOperation)
    {
        // Try to get the DebuggerDisplay attribute from the type
        Type type = migrationOperation.GetType();
        DebuggerDisplayAttribute? debuggerDisplay =
            type
                .GetCustomAttributes(typeof(DebuggerDisplayAttribute), true)
                .OfType<DebuggerDisplayAttribute>()
                .FirstOrDefault();
        if (debuggerDisplay != null && !string.IsNullOrWhiteSpace(debuggerDisplay.Value))
        {
            // Replace property placeholders with actual property values
            string value = debuggerDisplay.Value;
            // Find all {Property} placeholders
            foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                string placeholder = "{" + prop.Name + "}";
                if (value.Contains(placeholder, StringComparison.Ordinal))
                {
                    object? propValue = prop.GetValue(migrationOperation);
                    value = value.Replace(placeholder, propValue?.ToString() ?? "<null>");
                }
            }

            return value;
        }

        // Fallback: return type name and key properties if available
        IEnumerable<string> keyProps = type
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.Name.Equals("Table", StringComparison.OrdinalIgnoreCase) ||
                        p.Name.Equals("Name", StringComparison.OrdinalIgnoreCase))
            .Select(p => $"{p.Name}={p.GetValue(migrationOperation)}");
        string keys = string.Join(", ", keyProps);
        return string.IsNullOrWhiteSpace(keys) ? type.Name : $"{type.Name}({keys})";
    }
}