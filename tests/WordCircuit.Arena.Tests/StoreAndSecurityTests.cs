using WordCircuit.Arena.Api;
using WordCircuit.Arena.Domain;

namespace WordCircuit.Arena.Tests;

public sealed class StoreAndSecurityTests
{
    [Fact] public void SeatTokensAreAuthenticatedAndNotInPublicProjection()
    {
        var engine = new ArenaEngine(new Lexicon(["star", "tar"]));
        var host = Security.NewToken();
        var guest = Security.NewToken();
        var game = engine.Join(engine.Create("Agnes", Security.Hash(host)), "Alex", Security.Hash(guest));
        Assert.Equal(0, Security.Seat(game, host));
        Assert.Equal(1, Security.Seat(game, guest));
        Assert.Null(Security.Seat(game, "incorrect"));
        var json = System.Text.Json.JsonSerializer.Serialize(PublicGame.From(game));
        Assert.DoesNotContain(host, json);
        Assert.DoesNotContain(guest, json);
    }

    [Fact] public void OptimisticVersionCheckRejectsStaleUpdates()
    {
        var filename = Path.Combine(Path.GetTempPath(), "arena-test-" + Guid.NewGuid() + ".db");
        try
        {
            var store = new ArenaStore(filename);
            var engine = new ArenaEngine(new Lexicon(["star", "tar", "rat"]));
            var game = engine.Create("Agnes", "hash");
            store.Add(game);
            var joined = engine.Join(game, "Alex", "hash-two");
            Assert.True(store.Update(joined, game.Version));
            Assert.False(store.Update(joined, game.Version));
            Assert.Equal("Alex", store.Find(game.Id)!.GuestName);
            Assert.Equal(1, store.Find(game.Id)!.Version);
        }
        finally
        {
            if (File.Exists(filename)) File.Delete(filename);
        }
    }
}
