namespace Gachnang.Core.Api;

/// <summary>Defines the audience of the API.</summary>
public enum ApiAudience : byte
{
    /// <summary>The API is public and can be accessed by anyone.</summary>
    Public = 1,

    /// <summary>The API is private and can only be accessed by private systems.</summary>
    Private = 2,
}
