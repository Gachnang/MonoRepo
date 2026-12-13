using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

// ReSharper disable once UnusedType.Global Reason: Core-Library

namespace Gachnang.Core.Persistence.Extensions;

/// <summary>Extension methods for <see cref="DbContext" />.</summary>
public static class DbContextExtensions
{
    /// <summary>
    ///     Gets the differences between the current model and the snapshot model. The result should be empty if the
    ///     migrations are up-to-date, otherwise a migration-script is missing.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public static IReadOnlyList<MigrationOperation> GetModelDifferences(this DbContext dbContext)
    {
        // Get required services from the dbContext
        IMigrationsModelDiffer migrationModelDiffer = dbContext.GetService<IMigrationsModelDiffer>();
        IMigrationsAssembly migrationsAssembly = dbContext.GetService<IMigrationsAssembly>();
        IModelRuntimeInitializer modelRuntimeInitializer = dbContext.GetService<IModelRuntimeInitializer>();
        IDesignTimeModel designTimeModel = dbContext.GetService<IDesignTimeModel>();

        IModel model = designTimeModel.Model;

        // Get the snapshot model and finalize it
        IModel? snapshotModel = migrationsAssembly.ModelSnapshot?.Model;
        if (snapshotModel is IMutableModel mutableModel)
        {
            // Forces post-processing on the model such that it is ready for use by the runtime
            snapshotModel = mutableModel.FinalizeModel();
        }

        if (snapshotModel is not null)
        {
            // Validates and initializes the given model with runtime dependencies
            snapshotModel = modelRuntimeInitializer.Initialize(snapshotModel);
        }

        // Compute differences
        return migrationModelDiffer.GetDifferences(snapshotModel?.GetRelationalModel(), model.GetRelationalModel());
    }
}
