using WordCircuit.Arena.Api;
using WordCircuit.Arena.Domain;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => new Lexicon(File.ReadAllLines(
    Path.Combine(AppContext.BaseDirectory, "Data", "words.txt"))));
builder.Services.AddSingleton<ArenaEngine>();
builder.Services.AddSingleton<BotPlanner>();
builder.Services.AddSingleton<LiveRooms>();
builder.Services.AddSingleton(_ => new ArenaStore(builder.Configuration["ARENA_DB"] ??
    Path.Combine(AppContext.BaseDirectory, "arena.db")));

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseWebSockets();

app.MapGet("/health", () => Results.Ok(new { status = "ok", game = "WordCircuit Arena" }));
app.MapGet("/api/words", (string? prefix, Lexicon lexicon) =>
    Results.Ok(lexicon.Find(prefix)));

app.MapPost("/api/games", (CreateRequest request, ArenaEngine engine, ArenaStore store) =>
{
    try
    {
        var token = Security.NewToken();
        var game = engine.Create(request.PlayerName ?? "", Security.Hash(token));
        store.Add(game);
        return Results.Created($"/api/games/{game.Id}", new { game = PublicGame.From(game), token, seat = 0 });
    }
    catch (ArenaRuleException ex) { return RuleError(ex); }
});

app.MapGet("/api/games/{id:guid}", (Guid id, ArenaStore store) =>
    store.Find(id) is { } game ? Results.Ok(PublicGame.From(game)) : Results.NotFound(new { error = "game_not_found" }));

app.MapPost("/api/games/{id:guid}/join", async (Guid id, JoinRequest request, ArenaEngine engine,
    ArenaStore store, LiveRooms live) =>
{
    var game = store.Find(id);
    if (game is null) return Results.NotFound(new { error = "game_not_found" });
    try
    {
        var token = Security.NewToken();
        var joined = engine.Join(game, request.PlayerName ?? "", Security.Hash(token));
        if (!store.Update(joined, game.Version)) return Conflict();
        await live.Updated(id);
        return Results.Ok(new { game = PublicGame.From(joined), token, seat = 1 });
    }
    catch (ArenaRuleException ex) { return RuleError(ex); }
});

app.MapPost("/api/games/{id:guid}/bot", async (Guid id, ActionRequest request,
    ArenaEngine engine, ArenaStore store, LiveRooms live) =>
{
    var game = store.Find(id);
    if (game is null) return Results.NotFound(new { error = "game_not_found" });
    if (Security.Seat(game, request.Token) != 0) return Forbidden();
    try
    {
        var joined = engine.Join(game, "Arena Bot", "", true);
        if (!store.Update(joined, game.Version)) return Conflict();
        await live.Updated(id);
        return Results.Ok(PublicGame.From(joined));
    }
    catch (ArenaRuleException ex) { return RuleError(ex); }
});

app.MapPost("/api/games/{id:guid}/moves", async (Guid id, PlaceRequest request,
    ArenaEngine engine, BotPlanner bot, ArenaStore store, LiveRooms live) =>
{
    var game = store.Find(id);
    if (game is null) return Results.NotFound(new { error = "game_not_found" });
    var seat = Security.Seat(game, request.Token);
    if (seat is null) return Forbidden();
    try
    {
        var next = engine.Play(game, seat.Value, new ArenaPlacement(request.Row, request.Col, request.Direction, request.Word ?? ""));
        if (next.IsBot && next.NextPlayerIndex == 1 && !next.IsComplete) next = bot.TakeTurn(next);
        if (!store.Update(next, game.Version)) return Conflict();
        await live.Updated(id);
        return Results.Ok(PublicGame.From(next));
    }
    catch (ArenaRuleException ex) { return RuleError(ex); }
});

app.MapPost("/api/games/{id:guid}/pass", async (Guid id, ActionRequest request,
    ArenaEngine engine, BotPlanner bot, ArenaStore store, LiveRooms live) =>
{
    var game = store.Find(id);
    if (game is null) return Results.NotFound(new { error = "game_not_found" });
    var seat = Security.Seat(game, request.Token);
    if (seat is null) return Forbidden();
    try
    {
        var next = engine.Pass(game, seat.Value);
        if (next.IsBot && next.NextPlayerIndex == 1 && !next.IsComplete) next = bot.TakeTurn(next);
        if (!store.Update(next, game.Version)) return Conflict();
        await live.Updated(id);
        return Results.Ok(PublicGame.From(next));
    }
    catch (ArenaRuleException ex) { return RuleError(ex); }
});

app.MapGet("/api/leaderboard", (ArenaStore store) => Results.Ok(store.All()
    .Where(g => g.IsComplete)
    .SelectMany(g => new[] {
        new { Name = g.HostName, Score = g.Scores[0], Win = g.Winner == g.HostName },
        new { Name = g.GuestName ?? "Guest", Score = g.Scores[1], Win = g.Winner == g.GuestName }
    })
    .GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
    .Select(g => new { name = g.Key, wins = g.Count(x => x.Win), games = g.Count(), points = g.Sum(x => x.Score) })
    .OrderByDescending(g => g.wins).ThenByDescending(g => g.points).Take(20).ToArray()));

app.MapGet("/api/games/{id:guid}/live", async (HttpContext http, Guid id, LiveRooms live, ArenaStore store) =>
{
    if (store.Find(id) is null) { http.Response.StatusCode = 404; return; }
    if (!http.WebSockets.IsWebSocketRequest) { http.Response.StatusCode = 400; return; }
    using var socket = await http.WebSockets.AcceptWebSocketAsync();
    await live.Listen(id, socket, http.RequestAborted);
});

app.Run();

static IResult RuleError(ArenaRuleException ex) => Results.UnprocessableEntity(new { error = ex.Code, message = ex.Message });
static IResult Conflict() => Results.Conflict(new { error = "concurrent_update", message = "Game changed; refresh and try again." });
static IResult Forbidden() => Results.Json(new { error = "invalid_seat_token", message = "This seat requires its secret token." }, statusCode: 403);

public partial class Program { }
