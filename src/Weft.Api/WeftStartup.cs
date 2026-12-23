namespace Weft.Api;

/// <summary>
/// Prepares the database as the app starts (<see cref="ServiceRegistration.PrepareWeftAsync"/>): after the
/// bundled PostgreSQL is up, and before the message bus starts and creates its own tables, because Weft's are
/// only created in a database that has none yet.
/// </summary>
public sealed class WeftStartup(IServiceProvider services) : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken cancellationToken) => services.PrepareWeftAsync();

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
