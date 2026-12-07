using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using CommandLine;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;
using Faemiyah.BtDamageResolver.Api.Extensions;
using Faemiyah.Common.Hosting;
using Faemiyah.Common.Hosting.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Faemiyah.BtDamageResolver.DataImporter;

/// <summary>
/// Data importer main program class.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class Program
{
    private const string LogoText = @"Faemiyah";

    private const string Disclaimer = "This application is intended only for internal data entry and testing.";

    /// <summary>
    /// Main entry point.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>Zero on no errors, nonzero on error.</returns>
    public static int Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.AddFaemiyahLogging();
        builder.Services.ConfigureJsonSerializerOptions();
        builder.Services.AddRedisEntityRepositories();
        builder.Services.AddSingleton<RepositoryProvider>();
        builder.Services.AddSingleton<DataImporter>();
        using var host = builder.Build();

        var loggerFactory = host.Services.GetRequiredService<ILoggerFactory>();

        var logger = loggerFactory.CreateLogger("DataImporter");
        logger.LogInformation(LogoText);
        logger.LogInformation(Disclaimer);

        var result = Parser.Default.ParseArguments<DataImportOptions>(args)
            .MapResult(
                initOptions => RunDataImport(host.Services, logger, initOptions).Result,
                errs => 1);

        return result;
    }

    private static async Task<int> RunDataImport(IServiceProvider services, ILogger logger, DataImportOptions options)
    {
        try
        {
            var dataImporter = services.GetRequiredService<DataImporter>();
            await dataImporter.Work(options);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Data import failed");
            return 1;
        }

        return 0;
    }
}
