namespace WordCircuit.Arena.Domain;

/// <summary>
/// Pure game rules. Rows are 11-char strings, '.' represents an unoccupied square.
/// Placements must use dictionary words and connect to an existing tile after turn 1.
/// Existing matching tiles may be reused; every newly formed cross-word is validated.
/// No rack/tile-bag mechanic: this is an original, open-vocabulary board placement game.
/// </summary>
public sealed class ArenaEngine(Lexicon lexicon)
{
    public const int Size = 11;
    private static readonly int[] LetterValues = [1,3,3,2,1,4,2,4,1,8,5,1,3,1,1,3,10,1,1,1,1,4,4,8,4,10];

    public ArenaGame Create(string host, string hostTokenHash)
    {
        var name = ValidateName(host);
        return new ArenaGame(Guid.NewGuid(), name, null, hostTokenHash, null, false,
            Enumerable.Repeat(new string('.', Size), Size).ToArray(), [0, 0], 0, 0, [], DateTimeOffset.UtcNow, 0);
    }

    public ArenaGame Join(ArenaGame game, string guest, string guestTokenHash, bool bot = false)
    {
        if (game.GuestName is not null) throw Error("room_full", "This room already has two players.");
        var name = ValidateName(guest);
        if (string.Equals(name, game.HostName, StringComparison.OrdinalIgnoreCase))
            throw Error("duplicate_name", "Choose a different player name.");
        return game with { GuestName = name, GuestTokenHash = guestTokenHash, IsBot = bot, Version = game.Version + 1 };
    }

    public ArenaGame Play(ArenaGame game, int seat, ArenaPlacement placement)
    {
        EnsureTurn(game, seat);
        if (placement.Direction is not (Direction.Across or Direction.Down))
            throw Error("invalid_direction", "Choose Across or Down.");
        var word = Lexicon.Normalize(placement.Word);
        if (word.Length is < 2 or > Size || word.Any(c => c is < 'a' or > 'z'))
            throw Error("invalid_word", "Enter a word of 2–11 letters.");
        if (!lexicon.Contains(word)) throw Error("unknown_word", "That word is not in the demo dictionary.");
        if (placement.Row < 0 || placement.Col < 0 ||
            (placement.Direction == Direction.Across && placement.Col + word.Length > Size) ||
            (placement.Direction == Direction.Down && placement.Row + word.Length > Size))
            throw Error("out_of_bounds", "The word must fit entirely on the board.");

        var board = game.Board.Select(s => s.ToCharArray()).ToArray();
        var added = new HashSet<(int row, int col)>();
        bool hasExisting = game.Board.Any(r => r.Any(c => c != '.'));
        bool crossesExisting = false;
        for (var i = 0; i < word.Length; i++)
        {
            var row = placement.Row + (placement.Direction == Direction.Down ? i : 0);
            var col = placement.Col + (placement.Direction == Direction.Across ? i : 0);
            var current = board[row][col];
            if (current != '.' && current != word[i])
                throw Error("tile_collision", "Your word conflicts with a letter already on the board.");
            if (current != '.') crossesExisting = true;
            else { board[row][col] = word[i]; added.Add((row, col)); }
        }
        if (added.Count == 0) throw Error("no_new_tiles", "Place at least one new tile.");
        if (!hasExisting && !added.Contains((Size / 2, Size / 2)))
            throw Error("center_required", "The opening word must cross the centre star.");
        if (hasExisting && !crossesExisting && !added.Any(tile => HasNeighbor(game.Board, tile.row, tile.col)))
            throw Error("not_connected", "Connect your word to an existing letter.");

        var main = ReadWord(board, placement.Row, placement.Col, placement.Direction);
        if (!lexicon.Contains(main.word)) throw Error("invalid_main_word", $"The resulting word '{main.word}' is not in the dictionary.");
        var scored = new List<string> { main.word };
        int points = ScoreWord(board, main.coords, added);
        foreach (var tile in added)
        {
            var cross = ReadWord(board, tile.row, tile.col,
                placement.Direction == Direction.Across ? Direction.Down : Direction.Across);
            if (cross.coords.Count <= 1) continue;
            if (!lexicon.Contains(cross.word))
                throw Error("invalid_cross_word", $"Cross-word '{cross.word}' is not in the dictionary.");
            scored.Add(cross.word);
            points += ScoreWord(board, cross.coords, added);
        }
        if (added.Count >= 7) points += 35;
        var moves = game.Moves.Append(new MoveRecord(seat, main.word, placement.Row, placement.Col,
            placement.Direction, points, scored, DateTimeOffset.UtcNow)).ToArray();
        var scores = (int[])game.Scores.Clone();
        scores[seat] += points;
        return game with { Board = board.Select(r => new string(r)).ToArray(), Scores = scores,
            NextPlayerIndex = 1 - seat, ConsecutivePasses = 0, Moves = moves, Version = game.Version + 1 };
    }

    public ArenaGame Pass(ArenaGame game, int seat)
    {
        EnsureTurn(game, seat);
        return game with { NextPlayerIndex = 1 - seat, ConsecutivePasses = game.ConsecutivePasses + 1,
            Version = game.Version + 1 };
    }

    private static string ValidateName(string? name)
    {
        var value = name?.Trim() ?? "";
        if (value.Length is < 2 or > 24) throw Error("invalid_name", "Player names must be 2–24 characters.");
        return value;
    }

    private static void EnsureTurn(ArenaGame game, int seat)
    {
        if (game.IsComplete) throw Error("game_finished", "This match has ended.");
        if (game.GuestName is null) throw Error("waiting_for_player", "Join a second player or add the practice bot first.");
        if (seat != game.NextPlayerIndex) throw Error("not_your_turn", "It is the other player's turn.");
    }

    private static bool HasNeighbor(string[] rows, int row, int col) =>
        (row > 0 && rows[row - 1][col] != '.') ||
        (row < Size - 1 && rows[row + 1][col] != '.') ||
        (col > 0 && rows[row][col - 1] != '.') ||
        (col < Size - 1 && rows[row][col + 1] != '.');

    private static (string word, List<(int row, int col)> coords) ReadWord(char[][] board, int row, int col, Direction direction)
    {
        int dr = direction == Direction.Down ? 1 : 0;
        int dc = direction == Direction.Across ? 1 : 0;
        while (row - dr >= 0 && col - dc >= 0 && board[row - dr][col - dc] != '.') { row -= dr; col -= dc; }
        var cells = new List<(int row, int col)>();
        var letters = new List<char>();
        while (row < Size && col < Size && board[row][col] != '.')
        {
            cells.Add((row, col)); letters.Add(board[row][col]); row += dr; col += dc;
        }
        return (new string(letters.ToArray()), cells);
    }

    private static int ScoreWord(char[][] board, List<(int row, int col)> cells,
        HashSet<(int row, int col)> added)
    {
        int letterTotal = 0;
        int wordMultiplier = 1;
        foreach (var (row, col) in cells)
        {
            var letter = board[row][col];
            int letterMultiplier = 1;
            if (added.Contains((row, col)))
            {
                var bonus = BonusAt(row, col);
                if (bonus == "DL") letterMultiplier = 2;
                if (bonus == "TL") letterMultiplier = 3;
                if (bonus is "DW" or "ST") wordMultiplier *= 2;
                if (bonus == "TW") wordMultiplier *= 3;
            }
            letterTotal += LetterValues[letter - 'a'] * letterMultiplier;
        }
        return letterTotal * wordMultiplier;
    }

    public static string BonusAt(int row, int col)
    {
        if (row == Size / 2 && col == Size / 2) return "ST";
        if ((row is 0 or 10) && (col is 0 or 10)) return "TW";
        if ((row is 1 or 9) && (col is 1 or 9)) return "DW";
        if ((row is 2 or 8) && (col is 2 or 8)) return "TL";
        if ((row + col) % 7 == 0 && (row + col) > 0) return "DL";
        return "";
    }

    private static ArenaRuleException Error(string code, string message) => new(code, message);
}
