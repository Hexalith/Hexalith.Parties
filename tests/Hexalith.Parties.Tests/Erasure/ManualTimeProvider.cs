namespace Hexalith.Parties.Tests.Erasure;

/// <summary>
/// Deterministic <see cref="TimeProvider"/> supporting both <see cref="GetUtcNow"/> and
/// timer-based <see cref="Task.Delay(TimeSpan, TimeProvider, CancellationToken)"/> without wall-clock sleeps.
/// </summary>
internal sealed class ManualTimeProvider(DateTimeOffset initialUtc) : TimeProvider
{
    private readonly Lock _lock = new();
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _utcNow = initialUtc.ToUniversalTime();

    public override DateTimeOffset GetUtcNow()
    {
        lock (_lock)
        {
            return _utcNow;
        }
    }

    public void SetUtcNow(DateTimeOffset value)
    {
        List<ManualTimer> due;
        lock (_lock)
        {
            _utcNow = value.ToUniversalTime();
            due = CollectDueTimersLocked();
        }

        FireTimers(due);
    }

    public void Advance(TimeSpan delta)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delta, TimeSpan.Zero);
        List<ManualTimer> due;
        lock (_lock)
        {
            _utcNow += delta;
            due = CollectDueTimersLocked();
        }

        FireTimers(due);
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ManualTimer timer;
        bool fireImmediately = false;
        lock (_lock)
        {
            DateTimeOffset? nextFire = dueTime == Timeout.InfiniteTimeSpan ? null : _utcNow + dueTime;
            timer = new ManualTimer(this, callback, state, nextFire, period);
            if (dueTime == TimeSpan.Zero)
            {
                fireImmediately = true;
                timer.NextFireAt = period == Timeout.InfiniteTimeSpan || period <= TimeSpan.Zero
                    ? null
                    : _utcNow + period;
            }

            _timers.Add(timer);
        }

        if (fireImmediately)
        {
            callback(state);
        }

        return timer;
    }

    private List<ManualTimer> CollectDueTimersLocked()
    {
        List<ManualTimer> due = [];
        for (int index = _timers.Count - 1; index >= 0; index--)
        {
            ManualTimer timer = _timers[index];
            if (timer.IsDisposed)
            {
                _timers.RemoveAt(index);
                continue;
            }

            if (timer.NextFireAt is { } fireAt && fireAt <= _utcNow)
            {
                due.Add(timer);
                timer.NextFireAt = timer.Period == Timeout.InfiniteTimeSpan || timer.Period <= TimeSpan.Zero
                    ? null
                    : _utcNow + timer.Period;
            }
        }

        return due;
    }

    private static void FireTimers(List<ManualTimer> timers)
    {
        for (int index = 0; index < timers.Count; index++)
        {
            ManualTimer timer = timers[index];
            if (!timer.IsDisposed)
            {
                timer.Callback(timer.State);
            }
        }
    }

    private sealed class ManualTimer(
        ManualTimeProvider owner,
        TimerCallback callback,
        object? state,
        DateTimeOffset? nextFireAt,
        TimeSpan period) : ITimer
    {
        public TimerCallback Callback { get; } = callback;

        public object? State { get; } = state;

        public DateTimeOffset? NextFireAt { get; set; } = nextFireAt;

        public TimeSpan Period { get; private set; } = period;

        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (owner._lock)
            {
                if (IsDisposed)
                {
                    return false;
                }

                Period = period;
                NextFireAt = dueTime == Timeout.InfiniteTimeSpan ? null : owner._utcNow + dueTime;
                return true;
            }
        }

        public void Dispose()
        {
            lock (owner._lock)
            {
                IsDisposed = true;
                NextFireAt = null;
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
