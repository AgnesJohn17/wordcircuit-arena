# WordCircuit Arena

A browser-based multiplayer word-placement game showcasing backend engineering with ASP.NET Core, real-time communication, and persistent game state.

**C# · .NET 10 · REST APIs · WebSockets · SQLite · JavaScript · xUnit · Docker**

[Play live demo](https://wordcircuit-arena.onrender.com) · [Run locally](#quickstart) · [API reference](#api) · [Architecture](#architecture) · [Testing](#test-and-deployment)

## Highlights

- Interactive 11×11 board with premium squares, connected-word validation and scoring.
- Two-player rooms with invitation links and an optional greedy-search practice bot.
- REST endpoints and WebSocket notifications for live match updates.
- SQLite persistence with optimistic concurrency checks.
- Automated xUnit tests and GitHub Actions workflow; Docker configuration for local execution.

**Project status:** AI-assisted portfolio demonstration, runnable locally. A public demonstration is hosted on Render's free plan; room creation and bot gameplay have been manually demonstrated. The service may sleep when inactive, and saved games may be lost on restart. The game uses a limited demonstration dictionary and does not have a tile rack or bag.

## Live demo

**[Play WordCircuit Arena](https://wordcircuit-arena.onrender.com)**

Create a room and select **Play against Arena Bot** to try the game. Free hosting may delay the first request. Use a nickname rather than personal information.

## Gameplay screenshot

![WordCircuit Arena gameplay against the practice bot](gameplay-screenshot.png)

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

## Future improvements

- Broader licensed dictionary and optional letter racks.
- Stronger session recovery, abuse prevention and deployment hardening.
- Additional multiplayer integration and load testing.

## Development note

This project was created with AI assistance as a learning and portfolio starter. It is not affiliated with any commercial word game. Test coverage is documented above, but a clean test run and production readiness have not been independently verified.
