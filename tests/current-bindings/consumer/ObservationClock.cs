internal sealed class ObservationClock : TimeProvider
{
    internal DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch.AddDays(20000);
    internal bool ExpireOnSend { get; set; }
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (ExpireOnSend && dueTime == TimeSpan.FromSeconds(30)) dueTime = TimeSpan.Zero;
        return base.CreateTimer(callback, state, dueTime, period);
    }

    public override DateTimeOffset GetUtcNow() => Now;
}
