namespace WordCircuit.Arena.Domain;

/// <summary>
/// Deterministic greedy practice opponent. Scores candidate legal placements
/// and chooses the highest-scoring move; no claim of machine learning.
/// </summary>
public sealed class BotPlanner(ArenaEngine engine, Lexicon lexicon)
{
    public ArenaGame TakeTurn(ArenaGame game)
    {
        if (game.NextPlayerIndex != 1 || game.IsComplete || !game.IsBot) return game;
        ArenaGame? best = null;
        int bestPoints = -1;
        var anchors = new List<(int row, int col, char letter)>();
        for (int r = 0; r < ArenaEngine.Size; r++)
            for (int c = 0; c < ArenaEngine.Size; c++)
                if (game.Board[r][c] != '.') anchors.Add((r, c, game.Board[r][c]));

        foreach (var word in lexicon.Words.Where(w => w.Length <= 8))
        {
            foreach (var direction in new[] { Direction.Across, Direction.Down })
            {
                var candidates = new List<(int row, int col)>();
                if (anchors.Count == 0)
                {
                    for (int offset = 0; offset < word.Length; offset++)
                        candidates.Add((ArenaEngine.Size / 2 - (direction == Direction.Down ? offset : 0),
                            ArenaEngine.Size / 2 - (direction == Direction.Across ? offset : 0)));
                }
                else
                {
                    foreach (var anchor in anchors)
                        for (int offset = 0; offset < word.Length; offset++)
                            if (word[offset] == anchor.letter)
                                candidates.Add((anchor.row - (direction == Direction.Down ? offset : 0),
                                    anchor.col - (direction == Direction.Across ? offset : 0)));
                }
                foreach (var (r, c) in candidates.Distinct())
                {
                    if (r < 0 || c < 0 || r >= ArenaEngine.Size || c >= ArenaEngine.Size) continue;
                    try
                    {
                        var result = engine.Play(game, 1, new ArenaPlacement(r, c, direction, word));
                        var gained = result.Scores[1] - game.Scores[1];
                        if (gained <= bestPoints) continue;
                        bestPoints = gained;
                        best = result;
                    }
                    catch (ArenaRuleException) { /* Candidate is not legal; try another. */ }
                }
            }
        }
        return best ?? engine.Pass(game, 1);
    }
}
