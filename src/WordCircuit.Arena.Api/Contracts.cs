using WordCircuit.Arena.Domain;

namespace WordCircuit.Arena.Api;

public sealed record CreateRequest(string? PlayerName);
public sealed record JoinRequest(string? PlayerName);
public sealed record ActionRequest(string? Token);
public sealed record PlaceRequest(string? Token, string? Word, int Row, int Col, Direction Direction);

public sealed record PublicGame(Guid Id, string HostName, string? GuestName, bool IsBot,
    string[] Board, int[] Scores, int NextPlayerIndex, string Status, string? Winner,
    int ConsecutivePasses, IReadOnlyList<MoveRecord> Moves, int Version)
{
    public static PublicGame From(ArenaGame game) => new(game.Id, game.HostName, game.GuestName,
        game.IsBot, game.Board, game.Scores, game.NextPlayerIndex, game.Status, game.Winner,
        game.ConsecutivePasses, game.Moves, game.Version);
}
