using System;
using System.IO;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories;
using Faemiyah.BtDamageResolver.Api.Constants;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Faemiyah.BtDamageResolver.Client.Communication;
using Faemiyah.BtDamageResolver.Client.Logic;
using Faemiyah.Common.Hosting;
using Faemiyah.Common.Hosting.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace Faemiyah.BtDamageResolver.Client;

/// <summary>
/// Startup class for service.
/// </summary>
public class Startup
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Startup"/> class.
    /// </summary>
    /// <param name="configuration">The configuration to use.</param>
    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    /// <summary>
    /// The service configuration.
    /// </summary>
    public IConfiguration Configuration { get; }

    /// <summary>
    /// This method gets called by the runtime. Use this method to add services to the container.
    /// For more information on how to configure your application, see https://go.microsoft.com/fwlink/?LinkID=398940.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public void ConfigureServices(IServiceCollection services)
    {
        services.Configure<CompressionOptions>(Configuration.GetSection(Settings.CompressionOptionsBlockName));
        services.Configure<CircuitOptions>(options =>
        {
            options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromHours(1);

            // Each retained disconnected circuit keeps its scoped Redis subscription and processes its player's
            // messages as if the player were still connected. Idle circuits use no CPU, only memory, so this
            // cap is generous to let many paused phone clients reconnect to their existing circuit.
            options.DisconnectedCircuitMaxRetained = 256;
        })
        .Configure<HttpConnectionDispatcherOptions>(options =>
        {
            options.ApplicationMaxBufferSize = 1048576;
            options.TransportMaxBufferSize = 1048576;
        });
        services.AddLogging(conf => conf.AddFaemiyahLogging());

        services.AddDataProtection().SetApplicationName("BtDamageResolverClient").PersistKeysToFileSystem(new DirectoryInfo(Configuration["DataProtectionKeysPath"] ?? "/app/dpkeys/"));
        services.AddRazorPages();
        services.AddServerSideBlazor();
        services.AddSignalR(options =>
        {
            // Detailed SignalR errors echo server-side exception messages to the client, so only
            // enable them outside of Production to avoid leaking internal details.
            options.EnableDetailedErrors = !string.Equals(
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                Environments.Production,
                StringComparison.OrdinalIgnoreCase);
        });

        services.ConfigureJsonSerializerOptions();
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(
            Configuration.GetConnectionString(Settings.RedisConnectionStringName)
                ?? throw new InvalidOperationException($"No '{Settings.RedisConnectionStringName}' connection string configured.")));
        services.AddSingleton<IEntityRepository<Ammo, string>, RedisEntityRepository<Ammo>>();
        services.AddSingleton<IEntityRepository<ArcDiagram, string>, RedisEntityRepository<ArcDiagram>>();
        services.AddSingleton<IEntityRepository<ClusterTable, string>, RedisEntityRepository<ClusterTable>>();
        services.AddSingleton<IEntityRepository<CriticalDamageTable, string>, RedisEntityRepository<CriticalDamageTable>>();
        services.AddSingleton<IEntityRepository<GameEntry, string>, RedisEntityRepository<GameEntry>>();
        services.AddSingleton<IEntityRepository<PaperDoll, string>, RedisEntityRepository<PaperDoll>>();
        services.AddSingleton<IEntityRepository<Unit, string>, RedisEntityRepository<Unit>>();
        services.AddSingleton<IEntityRepository<Weapon, string>, RedisEntityRepository<Weapon>>();
        services.AddSingleton<CommonData>();
        services.AddSingleton<DataHelper>();
        services.AddScoped<LocalStorage>();
        services.AddScoped<ClientMessageDispatcher>();
        services.AddScoped<ResolverCommunicator>();
        services.AddScoped<UserStateController>();
    }

    /// <summary>
    /// Configure service.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <param name="env">The web host environment.</param>
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // The client port is published only on the host's loopback, but container port forwarding rewrites the source
        // address, so the reverse proxy is not seen as loopback. Trust forwarded headers from any source.
        var forwardedHeadersOptions = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };
        forwardedHeadersOptions.KnownIPNetworks.Clear();
        forwardedHeadersOptions.KnownProxies.Clear();
        app.UseForwardedHeaders(forwardedHeadersOptions);

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
        }

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAntiforgery();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapBlazorHub();
            endpoints.MapFallbackToPage("/_Host");
        });
    }
}