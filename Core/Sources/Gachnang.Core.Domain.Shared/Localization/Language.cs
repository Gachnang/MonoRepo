using System.Runtime.Serialization;

namespace Gachnang.Core.Localization;

/// <summary>Defines the supported languages.</summary>
public enum Language
{
    /// <summary>Represents the German language "De".</summary>
    [EnumMember(Value = LocalizationConsts.CultureCodeDe)]
    De = 1,

    /// <summary>Represents the Italian language "It".</summary>
    [EnumMember(Value = LocalizationConsts.CultureCodeIt)]
    It = 2,

    /// <summary>Represents the French language "Fr".</summary>
    [EnumMember(Value = LocalizationConsts.CultureCodeFr)]
    Fr = 4,

    /// <summary>Represents the English language "En".</summary>
    [EnumMember(Value = LocalizationConsts.CultureCodeEn)]
    En = 8,
}
