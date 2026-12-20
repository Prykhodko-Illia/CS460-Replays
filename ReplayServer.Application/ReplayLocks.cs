namespace ReplayServer.Application;

/// <summary>
/// One lock per replay: requests for the same replay run one after another, from loading it to saving it, so two
/// batches sent at the same time are numbered as if they came one by one. Requests for different replays do not
/// wait for each other.
/// </summary>
public sealed class ReplayLocks
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> locks = new();

    public async Task<T> RunAsync<T>(string id, Func<Task<T>> work, CancellationToken token)
    {
        var gate = locks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(token);
        try
        {
            return await work();
        }
        finally
        {
            gate.Release();
        }
    }
}
