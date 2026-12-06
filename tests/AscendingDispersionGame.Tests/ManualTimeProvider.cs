namespace AscendingDispersionGame.Tests;

/// <summary>Управляемые часы: время меняется только явно.</summary>
internal sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
