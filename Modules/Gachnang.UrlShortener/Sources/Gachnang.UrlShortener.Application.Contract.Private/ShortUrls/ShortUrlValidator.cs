using FluentValidation;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines a validator for <see cref="IShortUrl" />.</summary>
public sealed class ShortUrlValidator : AbstractValidator<ShortUrlCreateDto>
{
    /// <summary>Initializes a new instance of the <see cref="ShortUrlValidator" /> class.</summary>
    public ShortUrlValidator()
    {
        ConfigureShortUrl(this);
    }

    /// <summary>Configures the validation rules for <see cref="IShortUrl" />.</summary>
    private static void ConfigureShortUrl<TShortUrl>(AbstractValidator<TShortUrl> validator)
        where TShortUrl : IShortUrl
    {
        validator
            .RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(ShortUrlConsts.MaxNameLength)
            .MinimumLength(ShortUrlConsts.MinNameLength);

        validator.RuleFor(x => x.LongUrl).NotEmpty().MaximumLength(ShortUrlConsts.MaxLongUrlLength);
    }
}
