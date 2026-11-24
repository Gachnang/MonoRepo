namespace Gachnang.Aspire;

internal static class ConfigurationConsts
{
    /// <summary>The name of the Service used for Redis.</summary>
    public const string RedisServiceName = "redis";

    /// <summary>The name of the Container used for Redis.</summary>
    public const string RedisContainerName = "Gachnang.Aspire." + RedisServiceName;

    /// <summary>The name of the DataVolume used for Redis.</summary>
    public const string RedisDataVolumeName = RedisContainerName + ".DataVolume";

    /// <summary>The host port Redis is bound to, the container itself listens on 6379.</summary>
    public const int RedisPort = 7000;

    /// <summary>The name of the Service used for Sql.</summary>
    public const string SqlServerServiceName = "mssql";

    /// <summary>The name of the Container used for Sql.</summary>
    public const string SqlServerContainerName = "Gachnang.Aspire." + SqlServerServiceName;

    /// <summary>The name of the DataVolume used for Sql.</summary>
    public const string SqlServerDataVolumeName = SqlServerContainerName + ".DataVolume";

    /// <summary>The host port Sql is bound to, the container itself listens on 1433.</summary>
    public const int SqlPort = 7001;

    /// <summary>
    /// The tags for ressources.
    /// </summary>
    public static class Tags
    {
        public const string Infrastructure = "Infrastructure";
        public const string Database = "Database";
        public const string Gateway = "Gateway";
        public const string Service = "Service";
        public const string Job = "Job";
    }
}