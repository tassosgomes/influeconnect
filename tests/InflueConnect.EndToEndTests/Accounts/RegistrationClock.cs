namespace InflueConnect.EndToEndTests.Accounts;

internal sealed class RegistrationClock : TimeProvider
{
    private static readonly DateTimeOffset InitialTime = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private DateTimeOffset _currentTime = InitialTime;

    public override DateTimeOffset GetUtcNow() => _currentTime;

    public void Advance(TimeSpan duration) => _currentTime += duration;

    public void UseCurrentTime() => _currentTime = DateTimeOffset.UtcNow;

    public void Reset() => _currentTime = InitialTime;
}
