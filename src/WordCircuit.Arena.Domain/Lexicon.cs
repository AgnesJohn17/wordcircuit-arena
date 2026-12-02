namespace WordCircuit.Arena.Domain;

public sealed class Lexicon
{
    private readonly HashSet<string> _words;
    public Lexicon(IEnumerable<string> words)
    {
        _words = new HashSet<string>(words.Select(Normalize)
            .Where(w => w.Length is >= 2 and <= 11 && w.All(c => c is >= 'a' and <= 'z')),
            StringComparer.Ordinal);
        if (_words.Count == 0) throw new ArgumentException("A nonempty dictionary is required.");
    }

    public static string Normalize(string? value) => (value ?? "").Trim().ToLowerInvariant();
    public bool Contains(string? word) => _words.Contains(Normalize(word));
    public IReadOnlyList<string> Words => _words.OrderBy(w => w, StringComparer.Ordinal).ToArray();
    public IReadOnlyList<string> Find(string? prefix, int limit = 20)
    {
        var p = Normalize(prefix);
        return p.All(c => c is >= 'a' and <= 'z')
            ? _words.Where(w => w.StartsWith(p, StringComparison.Ordinal)).OrderBy(w => w)
                .Take(Math.Clamp(limit, 1, 30)).ToArray()
            : [];
    }
}
