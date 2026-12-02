# WordCircuit Arena 🎮

**An original two-player word-tile strategy game** with a polished browser UI, real-time match updates, a playable practice bot, and a C#/.NET game engine.

**Tech:** C# 14 · ASP.NET Core 10 · WebSockets · SQLite · HTML/CSS/JavaScript · xUnit · Docker · GitHub Actions.

> ⚠️ AI-assisted portfolio starter. This repository was created with AI assistance. Review the code, run the tests, learn the design, and contribute your own features before representing it as independently built in job applications. This is not affiliated with Zynga, Words With Friends, or any other commercial word game.

## Why it's an upgrade

| Previous WordCircuit | WordCircuit Arena |
| --- | --- |
| Enter a word in a text field | Place words on an interactive 11×11 game board |
| Chain words by their last letter | Connect horizontally or vertically, reusing existing letters |
| Simple turn order | Browser multiplayer rooms, separate secret seat tokens, and real-time updates |
| Single-word scoring | Premium squares, main words, perpendicular cross-words, and a 7-tile bonus |
| Two human players required | Optional deterministic greedy scoring bot |
| Basic page | Responsive dark-themed interface with move preview, board, scores, history and leaderboard |

**Note:** This is **not** a clone of Scrabble or Words With Friends. There is **no tile rack or tile bag**: players choose eligible dictionary words, place them on a board and score connected word formations. It is a scoped original word-placement game focused on backend engineering and gameplay rules.

## Quickstart

Requires [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet restore WordCircuit.Arena.slnx
dotnet test WordCircuit.Arena.slnx
dotnet run --project src/WordCircuit.Arena.Api/WordCircuit.Arena.Api.csproj --urls http://localhost:5082
```

Visit **http://localhost:5082** in a browser.

1. Enter a name and **Create a room**.
2. Choose **Play against Arena Bot**, or copy the invite link into a **different browser or device** and have a friend join.
3. Select a starting square on the board, enter a dictionary word and choose Across or Down.
4. Your opening word must cross the centre star. Every later word must connect to an existing tile. Existing letter overlaps must match.
5. Higher scores win after **30 placed words** or **two consecutive passes**.

Your private seat token is stored in that browser's `localStorage`. An invited player uses their own browser session. Do not share the seat token. A spectator can view a room with its invitation link but cannot submit moves unless they have joined an available seat.

### Dictionary limitations

The bundled `Data/words.txt` is a **small 406-entry demonstration list**. It intentionally makes the project easy to inspect but limits what players can place. Replace it with a **properly licensed word list** for broad vocabulary support; changes to dictionary contents in a running service can invalidate prior games. The engine supports 2–11-letter lowercase A–Z words.

## API

| Method | Endpoint | What it does |
| --- | --- | --- |
| POST | `/api/games` | Create a room; JSON `{"playerName":"Agnes"}`; returns host seat token |
| POST | `/api/games/{id}/join` | Join open room; JSON `{"playerName":"Alex"}`; returns guest seat token |
| POST | `/api/games/{id}/bot` | Start bot; JSON `{"token":"..."}` using host token |
| GET | `/api/games/{id}` | Return public game snapshot (never seat-token hashes) |
| POST | `/api/games/{id}/moves` | Submit `{"token":"...","word":"STAR","row":5,"col":4,"direction":0}` (`0`=Across; `1`=Down) |
| POST | `/api/games/{id}/pass` | Pass using `{"token":"..."}` |
| GET | `/api/games/{id}/live` | Native WebSocket for `{"type":"game_updated"}` notifications |
| GET | `/api/leaderboard` | Completed-game wins and points |
| GET | `/api/words?prefix=st` | Dictionary autocomplete |
| GET | `/health` | Health check |

Errors include `403` for invalid seat token, `404` for nonexistent room, `409` for concurrent update and `422` for illegal moves. Game state uses **optimistic database version checks** to prevent simultaneous stale updates.

## Gameplay engine

- A pure C# domain engine validates placement bounds, centre opening, matching overlaps, adjacency, dictionary words, turn order and perpendicular words.
- Scores are computed for each completed main word and cross-word. Existing letters count toward the word, but premium multipliers apply only to newly placed tiles.
- A practice opponent performs a bounded greedy search over candidate word placements and chooses the highest-scoring legal move it finds. **It is not machine-learning AI**.
- SQLite persists the entire game state. WebSocket messages are signals; clients refresh a REST snapshot after each state change.

## Test and deployment

```bash
dotnet test WordCircuit.Arena.slnx --configuration Release
```

The xUnit suite covers required centre placement, overlap and collision rules, bounds, turn order, scoring, disconnect-independent state persistence, authentication checks, bot turn handling and optimistic locking. The `.github/workflows/ci.yml` workflow restores, builds and tests on each push and pull request.

Run in Docker:

```bash
docker build -t wordcircuit-arena .
docker run --rm -p 8080:8080 -v arena-data:/app/data wordcircuit-arena
```

Visit http://localhost:8080.

## Architecture

```mermaid
flowchart LR
  Browser[Browser game UI] -->|REST JSON| API[ASP.NET Core endpoints]
  API --> Engine[Pure C# rules & scoring]
  API --> Store[(SQLite optimistic store)]
  API --> Bot[Greedy search opponent]
  API -->|WebSocket notifications| Browser
  Engine --> Lexicon[Dictionary / HashSet]
```

## Security and operational limitations

This is a **local/portfolio demonstration**, not a public production service. Client seat tokens are bearer secrets persisted as SHA-256 hashes, while the browser stores the raw token in localStorage. Room IDs are shareable; all holders of a room URL can read the public match state. There is no account system, user registration, durable rate-limiting, anti-abuse controls, HTTPS configuration, or distributed WebSocket coordination. SQLite is suited to one demo server instance, not distributed game infrastructure. Add identity management, access restrictions, input/request rate limits, telemetry and database hardening before public deployment.

## Next contributions worth making personally

1. Expand the licensed dictionary and implement seven-letter racks and a tile bag.
2. Add accounts, robust reconnect/session recovery and best-of-three matches.
3. Add multiplayer integration tests and load tests (for competing moves and WebSocket fan-out).
4. Document measured throughput and latency from a repeatable benchmark.
5. Add player rankings, matchmaking and end-to-end UX tests.

### Internship portfolio advice

Show the playable app and explain decisions about **C# objects, API contracts, concurrency, board algorithms, versioned persistence and WebSockets**. Be prepared to demonstrate tests running and walk through a real request end to end. Do not claim production scale, deployed hosting or measured performance until independently verified.
