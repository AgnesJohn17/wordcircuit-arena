using WordCircuit.Arena.Domain;

namespace WordCircuit.Arena.Tests;

public sealed class ArenaEngineTests
{
    private readonly ArenaEngine _engine = new(new Lexicon(["star", "start", "art", "rat", "tar", "at", "cat", "car", "are", "ear", "area", "seat", "eat", "tea", "tree", "read", "red", "dear", "road", "to", "or", "as", "scat", "arc", "bar"]));
    private ArenaGame NewGame()
    {
        var game = _engine.Create("Agnes", "hash-one");
        return _engine.Join(game, "Alex", "hash-two");
    }

    [Fact] public void StartsWithEmptyBoardAndWaitingStatus()
    {
        var game = _engine.Create("Agnes", "hash");
        Assert.Equal("waiting", game.Status);
        Assert.Equal(11, game.Board.Length);
        Assert.All(game.Board, row => Assert.Equal("...........", row));
    }

    [Fact] public void OpeningMoveMustCrossCentre()
    {
        var game = NewGame();
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 0, new(1, 1, Direction.Across, "star")));
        Assert.Equal("center_required", ex.Code);
    }

    [Fact] public void OpeningMoveScoresWithCentreMultiplier()
    {
        var game = _engine.Play(NewGame(), 0, new(5, 4, Direction.Across, "star"));
        Assert.Equal('s', game.Board[5][4]);
        Assert.Equal('t', game.Board[5][5]);
        Assert.Equal(2, game.Version); // Join + successful move.
        Assert.Equal(8, game.Scores[0]); // STAR = 1+1+1+1 -> doubled by centre star.
        Assert.Equal(1, game.NextPlayerIndex);
    }

    [Fact] public void MovesMustAlternate()
    {
        var game = _engine.Play(NewGame(), 0, new(5, 4, Direction.Across, "star"));
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 0, new(6, 5, Direction.Down, "at")));
        Assert.Equal("not_your_turn", ex.Code);
    }

    [Fact] public void RejectsConflictingLetterOnOccupiedSquare()
    {
        var game = _engine.Play(NewGame(), 0, new(5, 4, Direction.Across, "star"));
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 1, new(5, 4, Direction.Down, "cat")));
        Assert.Equal("tile_collision", ex.Code);
    }

    [Fact] public void AllowsVerticalOverlapAndScoresWord()
    {
        var game = _engine.Play(NewGame(), 0, new(5, 4, Direction.Across, "star"));
        var next = _engine.Play(game, 1, new(5, 5, Direction.Down, "tar"));
        Assert.Equal('t', next.Board[5][5]);
        Assert.Equal('a', next.Board[6][5]);
        Assert.Equal('r', next.Board[7][5]);
        Assert.True(next.Scores[1] > 0);
        Assert.Equal(2, next.Moves.Count);
    }

    [Fact] public void RejectsUnconnectedWord()
    {
        var game = _engine.Play(NewGame(), 0, new(5, 4, Direction.Across, "star"));
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 1, new(0, 0, Direction.Across, "cat")));
        Assert.Equal("not_connected", ex.Code);
    }

    [Fact] public void RejectsOutOfBounds()
    {
        var game = NewGame();
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 0, new(5, 9, Direction.Across, "star")));
        Assert.Equal("out_of_bounds", ex.Code);
    }

    [Fact] public void TwoPassesFinishGame()
    {
        var game = NewGame();
        game = _engine.Pass(game, 0);
        game = _engine.Pass(game, 1);
        Assert.True(game.IsComplete);
        Assert.Equal("Tie", game.Winner);
        Assert.Equal("complete", game.Status);
    }

    [Fact] public void CannotPlayInEmptyRoom()
    {
        var game = _engine.Create("Agnes", "hash");
        var ex = Assert.Throws<ArenaRuleException>(() => _engine.Play(game, 0, new(5, 4, Direction.Across, "star")));
        Assert.Equal("waiting_for_player", ex.Code);
    }

    [Fact] public void PractiseBotProducesMoveOrPass()
    {
        var lexicon = new Lexicon(["star", "tar", "rat", "art", "cat", "car", "at", "are", "ear", "bar", "as", "tea", "eat", "area"]);
        var engine = new ArenaEngine(lexicon);
        var game = engine.Create("Agnes", "hash");
        game = engine.Join(game, "Arena Bot", "", true);
        game = engine.Play(game, 0, new(5, 4, Direction.Across, "star"));
        var bot = new BotPlanner(engine, lexicon).TakeTurn(game);
        Assert.Equal(0, bot.NextPlayerIndex);
        Assert.True(bot.Version > game.Version);
    }
}
