using DefensiveToolkit.Contracts.Interfaces;

namespace Session.Logic.Wiring;

/// <summary>
/// Wraps an <see cref="IDefensivePolicyRunner"/> while owning and disposing additional policy resources created by wiring.
/// </summary>
internal sealed class DisposablePolicyRunner : IDefensivePolicyRunner, IAsyncDisposable, IDisposable
{
    private readonly IDefensivePolicyRunner _inner;
    private readonly IReadOnlyList<IAsyncDisposable> _asyncDisposables;
    private readonly IReadOnlyList<IDisposable> _disposables;
    private readonly Action<Exception>? _onDisposeException;
    private int _disposed;
    private Exception? _firstDisposeException;

    /// <summary>
    /// Captures the first dispose exception observed (best-effort disposal never throws).
    /// Useful for debugging in tests/diagnostics.
    /// </summary>
    public Exception? FirstDisposeException => _firstDisposeException;

    public DisposablePolicyRunner(
        IDefensivePolicyRunner inner,
        IReadOnlyList<IAsyncDisposable>? asyncDisposables = null,
        IReadOnlyList<IDisposable>? disposables = null,
        Action<Exception>? onDisposeException = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _asyncDisposables = asyncDisposables ?? Array.Empty<IAsyncDisposable>();
        _disposables = disposables ?? Array.Empty<IDisposable>();
        _onDisposeException = onDisposeException;
    }

    public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default)
        => _inner.ExecuteAsync(operation, cancellationToken);

    public void Dispose()
    {
        // Sync Dispose must not block on async work (deadlock risk under sync contexts).
        // Best-effort: dispose sync resources only. Async resources require DisposeAsync().
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;

        for (var i = _disposables.Count - 1; i >= 0; i--)
        {
            try { _disposables[i].Dispose(); }
            catch (Exception ex)
            {
                Interlocked.CompareExchange(ref _firstDisposeException, ex, null);
                _onDisposeException?.Invoke(ex);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
            return;

        // Dispose async resources first.
        for (var i = _asyncDisposables.Count - 1; i >= 0; i--)
        {
            try
            {
                await _asyncDisposables[i].DisposeAsync();
            }
            catch (Exception ex)
            {
                Interlocked.CompareExchange(ref _firstDisposeException, ex, null);
                _onDisposeException?.Invoke(ex);
            }
        }

        // Dispose sync resources next.
        for (var i = _disposables.Count - 1; i >= 0; i--)
        {
            try
            {
                _disposables[i].Dispose();
            }
            catch (Exception ex)
            {
                Interlocked.CompareExchange(ref _firstDisposeException, ex, null);
                _onDisposeException?.Invoke(ex);
            }
        }
    }
}


