using Gachnang.Aspire;
using Microsoft.Extensions.Hosting;

namespace Gachnang.Auth;

/// <summary>The entry point for the Gachnang.Auth.Migrator.Runner application.</summary>
public static class Program
{
    /// <summary>Main method for the application.</summary>
    public static void Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.AddServiceDefaults();
        builder.Services.AddGachnangAuthMigrator();

        IHost app = builder.Build();
        app.Run();
    }
}
