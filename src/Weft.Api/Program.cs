using JasperFx;
using Weft.Api;
using Weft.Api.Database;
using Weft.Contracts;
using Weft.Core;
using Wolverine;
using Wolverine.Http;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = WebPage.Folder(),
});

// Everything Weft writes lives under Data:Root, which can hold a settings.json of its own.
DataFolders.UseDataRoot(builder.Configuration);
// Weft runs its own PostgreSQL unless Database:Mode is External. This sets the connection string, so it comes
// before anything reads it.
var database = BundledDatabase.Configure(builder.Configuration);
if (database is not null)
{
    builder.Services.AddSingleton(database);
    builder.Services.AddHostedService<BundledDatabaseLifetime>();
}

// Creates Weft's tables as the app starts, after the database and before the message bus, which creates its own.
// Registered before UseWolverine, so it runs first.
builder.Services.AddHostedService<WeftStartup>();

builder.Services.AddWeft(builder.Configuration);
builder.Logging.AddWeftLogViewer();

// HTTP always; HTTPS too when Https:Mode is SelfSigned or Certificate.
var certificates = builder.Services.AddWeftHttps(builder.Configuration);
builder.WebHost.ConfigureKestrel(certificates.Configure);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<WeftExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddWeftWebPage();
// Request and response bodies use JSON made at build time (each enum says it is written as text).
builder.Services.ConfigureHttpJsonOptions(json =>
{
    json.SerializerOptions.TypeInfoResolverChain.Insert(0, ContractJsonContext.Default);
    json.SerializerOptions.TypeInfoResolverChain.Insert(1, ApiJsonContext.Default);
});

// Wolverine runs the HTTP endpoints (Endpoints/) and the message handlers (Messaging/). Messages the managers
// publish are kept in PostgreSQL with their data, so they survive a restart.
builder.Host.UseWolverine(wolverine =>
{
    wolverine.UseWeftMessageStorage(builder.Configuration);
    wolverine.ResolveWeftServicesFromContainer();
});
builder.Services.UseWeftGeneratedCode();
builder.Services.AddWolverineHttp();

var app = builder.Build();

app.UseExceptionHandler();
app.UseWeftSecurityHeaders();
app.UseWeftProxyHeaders();
app.UseWeftCrossSiteCheck();
app.UseWeftHttpsRedirect();
app.UseWeftWebPage();
// M1 adds sign-in here (UseAuthentication, UseAuthorization) and requires it on every endpoint and on /openapi.
app.MapOpenApi();
// A Swagger page at /docs for trying the API.
app.UseSwaggerUI(swagger =>
{
    swagger.RoutePrefix = "docs";
    swagger.DocumentTitle = "Weft API";
    swagger.SwaggerEndpoint("/openapi/v1.json", "Weft API");
});
app.MapGet("/health", () => Results.Ok(new HealthResponse("ok"))).ExcludeFromDescription();

app.MapWolverineEndpoints();

app.MapWeftWebPage();

// `dotnet run -- codegen write` writes the code Wolverine runs in Release builds; see CONTRIBUTING.md. It stops here,
// before anything touches the database.
if (args is ["codegen", ..])
{
    return await app.RunJasperFxCommands(args);
}

try
{
    // Starts the bundled database and creates the tables first (BundledDatabaseLifetime, WeftStartup).
    await app.StartAsync();
    await app.WaitForShutdownAsync();
    return 0;
}
finally
{
    // Normally stopped with the app already; this covers a start that failed part way.
    if (database is not null)
    {
        await database.StopAsync(app.Services.GetRequiredService<ILogger<BundledDatabase>>());
    }
}
