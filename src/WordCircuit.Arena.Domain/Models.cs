namespace WordCircuit.Arena.Domain;

public sealed class ArenaRuleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public enum Direction { Across, Down }

public sealed record MoveRecord(
    int PlayerIndex, string Word, int Row, int Col, Direction Direction,
    int Points, IReadOnlyList<string> ScoredWords, DateTimeOffset PlayedAt);

public sealed record ArenaGame(
    Guid Id,
    string HostName,
    string? GuestName,
    string HostTokenHash,
    string? GuestTokenHash,
    bool IsBot,
    string[] Board,
    int[] Scores,
    int NextPlayerIndex,
    int ConsecutivePasses,
    IReadOnlyList<MoveRecord> Moves,
    DateTimeOffset CreatedAt,
    int Version)
{
    public bool IsComplete => ConsecutivePasses >= 2 || Moves.Count >= 30;
    public string Status => IsComplete ? "complete" : GuestName is null ? "waiting" : "playing";
    public string? Winner => !IsComplete ? null : Scores[0] == Scores[1]
        ? "Tie" : Scores[0] > Scores[1] ? HostName : GuestName;
}

public sealed record ArenaPlacement(int Row, int Col, Direction Direction, string Word);
