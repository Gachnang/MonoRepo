using Microsoft.Extensions.Localization;

namespace Gachnang.Core.Localization;

internal sealed class NullStringLocalizerFactory : IStringLocalizerFactory
{
    /// <inheritdoc />
    public IStringLocalizer Create(string baseName, string location)
    {
        return new NullStringLocalizer<object>();
    }

    /// <inheritdoc />
    public IStringLocalizer Create(Type resourceSource)
    {
        Type localizerType = typeof(NullStringLocalizer<>).MakeGenericType(resourceSource);
        return (IStringLocalizer)Activator.CreateInstance(localizerType)!;
    }
}
