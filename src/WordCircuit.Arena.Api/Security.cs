using System.Security.Cryptography;
using System.Text;
using WordCircuit.Arena.Domain;

namespace WordCircuit.Arena.Api;

public static class Security
{
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    public static string Hash(string token) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public static int? Seat(ArenaGame game, string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256) return null;
        var supplied = Convert.FromHexString(Hash(token));
        if (CryptographicOperations.FixedTimeEquals(supplied, Convert.FromHexString(game.HostTokenHash))) return 0;
        if (!game.IsBot && game.GuestTokenHash is { } guest &&
            CryptographicOperations.FixedTimeEquals(supplied, Convert.FromHexString(guest))) return 1;
        return null;
    }
}
