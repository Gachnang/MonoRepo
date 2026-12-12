namespace Gachnang.Core.Identity;

/// <summary>Defines the default roles used by the application.</summary>
public static class GachnangRoles
{
    /// <summary>The role for the system.</summary>
    public const string System = nameof(System);

    /// <summary>The role for the developers.</summary>
    public const string Developer = nameof(Developer);

    /// <summary>All the roles.</summary>
    public static string[] AllRoles =>
    [
        System, Developer,
    ];
}
