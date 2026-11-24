namespace Gachnang.Aspire;

internal static class ConfigurationConsts
{
    /// <summary>The name of the Service used for Redis.</summary>
    public const string RedisServiceName = "Redis";

    /// <summary>The name of the Container used for Redis.</summary>
    public const string RedisContainerName = "Gachnang.Aspire." + RedisServiceName;

    /// <summary>The name of the DataVolume used for Redis.</summary>
    public const string RedisDataVolumeName = RedisContainerName + ".DataVolume";

    /// <summary>The port used for Redis (Default of service would be 6379).</summary>
    public const int RedisPort = 6000;

    /// <summary>The name of the Service used for Sql.</summary>
    public const string SqlServerServiceName = "Sql";

    /// <summary>The name of the Container used for Sql.</summary>
    public const string SqlServerContainerName = "Gachnang.Aspire." + SqlServerServiceName;

    /// <summary>The name of the DataVolume used for Sql.</summary>
    public const string SqlServerDataVolumeName = SqlServerContainerName + ".DataVolume";

    /// <summary>The port used for Sql. (Default of service would be 1433)</summary>
    public const int SqlPort = 6001;

    /// <summary>
    ///     Infrastructure-Services are bound to a port offset to avoid conflicts with other services.
    ///     <para>
    ///         For example, Redis runs on port 6000 proxied by aspire for the services. Additionally, it is bound to
    ///         localhost to 7000 (6000 + 1000) to allow other tools outside of aspire to connect to the service.
    ///     </para>
    /// </summary>
    public const int BindPortOffset = 1000;
}