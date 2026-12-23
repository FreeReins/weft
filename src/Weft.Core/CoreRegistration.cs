using Weft.Accounts;
using Weft.Contracts;
using Weft.Operations;
using Weft.Boards;
using Weft.ResourceAccess;
using Weft.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Postgresql;

namespace Weft.Core;

/// <summary>
/// Wires up everything behind the manager interfaces in <c>Weft.Contracts.Services</c>: managers, engines,
/// resource accessors and utilities, the PostgreSQL database and the message bus's storage in it.
/// </summary>
public static class CoreRegistration
{
    /// <summary>The schema that holds the message bus's own tables, next to Weft's.</summary>
    public const string MessagingSchema = "wolverine";

    public static IServiceCollection AddWeftCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddUtilities();

        // Resource access: PostgreSQL and the backup folder.
        services.AddResourceAccess(new ResourceAccessOptions(
            ConnectionString(configuration),
            StoragePath(configuration, "Data:Backups", "backups")));

        // Subsystems in their own projects.
        services.AddAccounts();
        services.AddBoards();
        services.AddOperations();

        return services;
    }

    /// <summary>
    /// Keeps the message bus's messages in PostgreSQL, in the <see cref="MessagingSchema"/> schema, so commands and
    /// events published by the managers are saved in the same transaction as their data and survive a restart.
    /// Their JSON comes from <see cref="ContractJsonContext"/>, made at build time.
    /// </summary>
    public static void UseWeftMessageStorage(this WolverineOptions wolverine, IConfiguration configuration)
    {
        wolverine.UseSystemTextJsonForSerialization(json => json.TypeInfoResolverChain.Insert(0, ContractJsonContext.Default));
        wolverine.PersistMessagesWithPostgresql(ConnectionString(configuration), MessagingSchema);
        wolverine.UseEntityFrameworkCoreTransactions();
        wolverine.Policies.UseDurableLocalQueues();
        wolverine.UseWeftQueues();
        wolverine.UseWeftErrorPolicies();
    }

    /// <summary>
    /// Each handler of an event runs on its own (it can fail, retry or wait without holding up the others), on the
    /// queue named by its <c>[StickyHandler]</c>; Wolverine 7 always gives each handler type its own chain. Queue
    /// routing stays in this one method, so a queue can later move to another transport without touching the handlers.
    /// </summary>
    private static void UseWeftQueues(this WolverineOptions wolverine)
    {
        wolverine.Durability.MessageIdentity = MessageIdentity.IdAndDestination;

        wolverine.LocalQueue(MessageQueues.Maintenance).UseDurableInbox().Sequential();
        wolverine.LocalQueue(MessageQueues.Live).BufferedInMemory();
    }

    /// <summary>
    /// Retries come from here, never from handlers. A database that hiccups is retried at once, then later; an
    /// outside service that is down is retried over the next half hour; anything else is a bug, and goes straight to
    /// the dead-letter table (wolverine_dead_letters), where it can be replayed once fixed.
    /// </summary>
    private static void UseWeftErrorPolicies(this WolverineOptions wolverine)
    {
        wolverine.Policies.OnException<NpgsqlException>(exception => exception.IsTransient)
            .Or<TimeoutException>()
            .Or<DbUpdateException>(exception => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            .RetryWithCooldown(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(1))
            .Then.ScheduleRetry(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30))
            .Then.MoveToErrorQueue();

        wolverine.Policies.OnException<HttpRequestException>()
            .Or<TaskCanceledException>()
            .Or<TransientDeliveryException>()
            .ScheduleRetry(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30))
            .Then.MoveToErrorQueue();

        wolverine.Policies.OnAnyException().MoveToErrorQueue();
    }

    /// <summary>
    /// Creates Weft's tables on first start and applies any newer migrations on later ones
    /// (ResourceAccessRegistration.InitializeDatabaseAsync). Waits for PostgreSQL to accept connections first, so Weft can start at the
    /// same time as its database. Other errors, such as a wrong password, fail straight away. Run it before the
    /// message bus starts, so no handler meets an old schema.
    /// </summary>
    public static Task InitializeWeftDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default) =>
        services.InitializeDatabaseAsync(cancellationToken);

    /// <summary>
    /// Resolves a path to a file Weft ships with from settings. Relative paths are
    /// relative to the application folder.
    /// </summary>
    public static string DataPath(IConfiguration configuration, string key, string fallback) =>
        Resolve(AppContext.BaseDirectory, configuration[key] is { Length: > 0 } configured ? configured : fallback);

    /// <summary>
    /// The folder that holds everything Weft writes and must keep: its database, session keys, HTTPS certificate,
    /// backups and settings.json (Data:Root). A relative path is relative to the application folder, which is also the
    /// default; the container image sets /data.
    /// </summary>
    public static string DataRoot(IConfiguration configuration) => DataPath(configuration, "Data:Root", ".");

    /// <summary>Resolves a path to something Weft writes, from settings. Relative paths are relative to <see cref="DataRoot"/>.</summary>
    public static string StoragePath(IConfiguration configuration, string key, string fallback) =>
        Resolve(DataRoot(configuration), configuration[key] is { Length: > 0 } configured ? configured : fallback);

    private static string Resolve(string folder, string path) =>
        Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(folder, path));

    private static string ConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString("Weft")
        ?? throw new InvalidOperationException("Set the ConnectionStrings__Weft setting to a PostgreSQL connection string.");
}
