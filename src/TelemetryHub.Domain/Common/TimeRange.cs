namespace TelemetryHub.Domain.Common;

/// <summary>
/// Representa um intervalo de tempo fechado em início e aberto em fim [start, end).
/// </summary>
public readonly record struct TimeRange(DateTimeOffset Start, DateTimeOffset End)
{
    public TimeRange()
        : this(DateTimeOffset.MinValue, DateTimeOffset.MaxValue)
    {
    }

    public bool IsValid => Start <= End;

    public static TimeRange Create(DateTimeOffset start, DateTimeOffset end)
    {
        if (start > end)
        {
            throw new ArgumentException("Start não pode ser maior que End.", nameof(start));
        }

        return new TimeRange(start, end);
    }

    public bool Contains(DateTimeOffset value) => value >= Start && value < End;

    public override string ToString() => $"[{Start:u} - {End:u})";
}

