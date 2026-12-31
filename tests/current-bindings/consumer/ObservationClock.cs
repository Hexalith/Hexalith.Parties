internal sealed class ObservationClock : TimeProvider
{
    internal DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch.AddDays(20000);
    public override DateTimeOffset GetUtcNow() => Now;
}
