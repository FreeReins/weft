using Weft.Api.Https;
using Weft.Api.Live;
using Weft.Api.Logging;
using Weft.Core;
using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.AspNetCore.HttpOverrides;
using Wolverine;

namespace Weft.Api;

/// <summary>The composition root: wires the core, HTTPS, logging and live updates together.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddWeft(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddWeftCore(configuration);
        services.AddSingleton<LiveUpdates>();
        return services;
    }

    /// <summary>
    /// Keeps the recent log entries in memory as well as writing them to the console, so admins can read them under
    /// Settings, Logs. The Logging:LogLevel filters apply to both.
    /// </summary>
    public static ILoggingBuilder AddWeftLogViewer(this ILoggingBuilder logging)
    {
        logging.Services.AddSingleton<LogBuffer>();
        logging.Services.AddSingleton<ILoggerProvider, LogBufferProvider>();
        return logging;
    }

    /// <summary>
    /// Wolverine generates the code that calls endpoints and handlers. The managers are built by the container
    /// (they need the database context and HTTP clients), so Wolverine is told to ask the container for them.
    /// </summary>
    public static void ResolveWeftServicesFromContainer(this WolverineOptions wolverine)
    {
        // One line per manager interface: wolverine.CodeGeneration.AlwaysUseServiceLocationFor<IBoardManager>();
        _ = wolverine;
    }

    /// <summary>
    /// Where the code that calls endpoints and handlers comes from. Debug builds generate and compile it at startup
    /// (WolverineFx.RuntimeCompilation, Debug only), so a changed endpoint or handler needs no extra step. Release
    /// builds only load the code that <c>dotnet run -- codegen write</c> wrote into Internal/Generated before the
    /// build, which the container build does; they never compile while running, so they ship without Roslyn, and
    /// startup stops with an error naming any endpoint or handler whose code is missing.
    /// </summary>
    public static void UseWeftGeneratedCode(this IServiceCollection services)
    {
#if DEBUG
        const TypeLoadMode mode = TypeLoadMode.Dynamic;
#else
        const TypeLoadMode mode = TypeLoadMode.Static;
#endif
        services.CritterStackDefaults(defaults =>
        {
            foreach (var profile in new[] { defaults.Development, defaults.Production })
            {
                profile.GeneratedCodeMode = mode;
                profile.AssertAllPreGeneratedTypesExist = mode == TypeLoadMode.Static;
            }
        });
    }

    /// <summary>
    /// Checks the data folders can be written, then loads the HTTPS certificate (creating a self-signed one on first
    /// start) and registers what serves HTTPS. This runs before the app is built because the web server needs the
    /// certificate to start listening, which also makes it the first place a badly mounted folder is noticed.
    /// </summary>
    public static CertificateStore AddWeftHttps(this IServiceCollection services, IConfiguration configuration)
    {
        DataFolders.RequireWritable(KeysFolder(configuration), "Data:SessionKeys");
        DataFolders.RequireWritable(CoreRegistration.StoragePath(configuration, "Data:Backups", "backups"), "Data:Backups");

        var options = configuration.GetSection("Https").Get<HttpsOptions>() ?? new HttpsOptions();
        var certificates = new CertificateStore(options, KeysFolder(configuration));
        certificates.Load();

        services.AddSingleton(certificates);
        services.AddSingleton<HttpsPolicy>();
        return certificates;
    }

    /// <summary>
    /// Behind a reverse proxy listed in Https:TrustedProxies, takes the visitor's address and whether they used HTTPS
    /// from the proxy's X-Forwarded-For and X-Forwarded-Proto headers. Off unless proxies are listed, because
    /// anyone could send those headers otherwise.
    /// </summary>
    /// <exception cref="InvalidOperationException">An entry in Https:TrustedProxies isn't an address or a network.</exception>
    public static void UseWeftProxyHeaders(this WebApplication app)
    {
        var trusted = app.Services.GetRequiredService<CertificateStore>().Options.TrustedProxies
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (trusted.Length == 0)
        {
            return;
        }

        var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
        forwarded.KnownProxies.Clear();
        forwarded.KnownIPNetworks.Clear();
        foreach (var entry in trusted)
        {
            if (entry.Contains('/') && System.Net.IPNetwork.TryParse(entry, out var network))
            {
                forwarded.KnownIPNetworks.Add(network);
            }
            else if (System.Net.IPAddress.TryParse(entry, out var address))
            {
                forwarded.KnownProxies.Add(address);
            }
            else
            {
                throw new InvalidOperationException(
                    $"\"{entry}\" in Https:TrustedProxies isn't an IP address (10.0.0.5) or a network (172.16.0.0/12).");
            }
        }

        app.UseForwardedHeaders(forwarded);
    }

    /// <summary>
    /// The browser rules for Weft's own page: scripts, style sheets, images and API calls only from Weft
    /// itself, no plugins, and no other site showing Weft in a frame. Inline style attributes stay allowed,
    /// since the page's components use them for layout; inline scripts and style elements are refused.
    /// </summary>
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; style-src-elem 'self'; " +
        "style-src-attr 'unsafe-inline'; img-src 'self'; font-src 'self'; connect-src 'self'; object-src 'none'; " +
        "base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    /// <summary>For the Swagger page at /docs, whose bundled script and styles Weft doesn't control: framing only.</summary>
    private const string DocsContentSecurityPolicy = "frame-ancestors 'none'; object-src 'none'";

    /// <summary>
    /// For the help pages at /help, built by Zensical, whose theme uses inline scripts and styles. Everything still
    /// comes from Weft itself: the pages are static files built into the image, with no outside requests.
    /// </summary>
    private const string HelpContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
        "font-src 'self'; connect-src 'self'; worker-src 'self' blob:; object-src 'none'; base-uri 'self'; " +
        "form-action 'self'; frame-ancestors 'none'";

    /// <summary>
    /// Adds the security headers to every response: the Content-Security-Policy above, no guessing at file types
    /// (so a stored photo is only ever shown as an image), no framing by other sites, and no addresses sent to
    /// other sites when a link is followed.
    /// </summary>
    public static void UseWeftSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = context.Request.Path.StartsWithSegments("/docs") ? DocsContentSecurityPolicy
                : context.Request.Path.StartsWithSegments("/help") ? HelpContentSecurityPolicy
                : ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY"; // for browsers that predate frame-ancestors
            headers["Referrer-Policy"] = "same-origin";
            await next(context);
        });
    }

    /// <summary>
    /// Sends plain HTTP requests to HTTPS when "always use HTTPS" is on, and with a certificate you provide, tells
    /// browsers to use HTTPS by themselves next time (HSTS).
    /// </summary>
    public static void UseWeftHttpsRedirect(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var policy = context.RequestServices.GetRequiredService<HttpsPolicy>();
            if (policy.ShouldRedirect(context.Request))
            {
                // Temporary, so turning the setting off again takes effect in every browser.
                context.Response.Redirect(policy.HttpsUrl(context.Request), permanent: false, preserveMethod: true);
                return;
            }

            if (policy.ShouldSendHsts(context.Request))
            {
                context.Response.Headers.StrictTransportSecurity = HttpsPolicy.HstsHeader;
            }

            await next(context);
        });
    }

    /// <summary>
    /// Runs once at startup, before the app starts serving: creates the database tables (before the message bus
    /// creates its own, see <see cref="CoreRegistration.InitializeWeftDatabaseAsync"/>).
    /// </summary>
    public static async Task PrepareWeftAsync(this IServiceProvider services)
    {
        // Renewals and certificate problems found after startup are logged from here on.
        services.GetRequiredService<CertificateStore>().Logger =
            services.GetRequiredService<ILoggerFactory>().CreateLogger("Weft.Https");

        await services.InitializeWeftDatabaseAsync();
    }

    /// <summary>The folder for files Weft creates and must keep: session keys and its own HTTPS certificate.</summary>
    private static string KeysFolder(IConfiguration configuration) => CoreRegistration.StoragePath(configuration, "Data:SessionKeys", "keys");
}
