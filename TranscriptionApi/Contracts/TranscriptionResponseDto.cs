using TranscriptionApi.Application;

namespace TranscriptionApi.Contracts;

public sealed class TranscriptionResponseDto
{
    public required string Text { get; init; }

    public string? Language { get; init; }

    public IReadOnlyList<TranscriptionSegmentDto>? Segments { get; init; }

    public static TranscriptionResponseDto From(TranscriptionResult result) =>
        new()
        {
            Text = result.Text,
            Language = result.Language,
            Segments = result.Segments?.Select(static s => new TranscriptionSegmentDto
            {
                Id = s.Id,
                Start = s.Start,
                End = s.End,
                Text = s.Text,
            }).ToList(),
        };
}

public sealed class TranscriptionSegmentDto
{
    public int Id { get; init; }

    public double Start { get; init; }

    public double End { get; init; }

    public required string Text { get; init; }
}
