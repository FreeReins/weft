namespace Weft.Utilities;

/// <summary>
/// Lets one first-run setup run at a time, so two people setting Weft up at once can't both become the first admin.
/// Lives in this process only, which is enough for one Weft per database (CONTRIBUTING.md lists such state).
/// </summary>
public sealed class SetupLock
{
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>Waits for any other setup to finish. Dispose the result to let the next one in.</summary>
    public async Task<IDisposable> TakeAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        return new Release(gate);
    }

    private sealed class Release(SemaphoreSlim gate) : IDisposable
    {
        public void Dispose() => gate.Release();
    }
}
