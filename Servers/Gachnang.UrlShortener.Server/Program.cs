// ReSharper disable ClassNeverInstantiated.Global

using Gachnang.Aspire;

namespace Gachnang.UrlShortener;

internal static class Program
{
    /// <summary>Entry point for the application.</summary>
    /// <param name="args">Contains command-line arguments passed to the application.</param>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();

        builder.Services.AddGachnangUrlShortenerApi();
        builder.Services.AddGachnangUrlShortenerApplication();
        builder.Services.AddGachnangUrlShortenerPersistence();

        WebApplication app = builder.Build();

        app.MapDefaultEndpoints();

        app.UseGachnangUrlShortenerApi();

        app.Run();
    }
}
