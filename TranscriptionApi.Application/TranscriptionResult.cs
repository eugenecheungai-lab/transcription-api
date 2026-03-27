namespace TranscriptionApi.Application;

public sealed class TranscriptionResult
{
    public required string Text { get; init; }

    public string? Language { get; init; }

    public IReadOnlyList<TranscriptionSegment>? Segments { get; init; }
}

public sealed class TranscriptionSegment
{
    public required int Id { get; init; }

    public double Start { get; init; }

    public double End { get; init; }

    public required string Text { get; init; }
}
