# Engineering decisions for interview discussion

## 1. Domain rules vs API transport

`ArenaEngine` is a pure C# class: it knows nothing about HTTP, WebSockets or SQLite. This separation lets xUnit test word-placement rules directly and avoids coupling gameplay decisions to request/response code. Commands are validated in the engine, not just the browser.

## 2. Optimistic concurrency

Each snapshot has a version. `ArenaStore.Update` uses a single SQLite statement constrained by `WHERE id = ... AND version = ...`. Two competing moves based on the same version cannot both commit. The loser gets HTTP 409 and must reload. This is suitable for a single-host demo and illustrates a real multiplayer consistency problem.

## 3. Broadcast notifications

WebSockets send only `game_updated` notifications. The browser fetches the authoritative state using REST. This minimizes the payload and avoids maintaining separate client-side event replay logic. A five-second polling fallback also refreshes stalled connections.

## 4. Bot search

`BotPlanner` generates candidate placements by aligning letters of dictionary words with already occupied squares. It calls the same `ArenaEngine.Play` validator used for people, then chooses the highest immediate score. It is intentionally greedy, not a learned model. It can pass if no legal move exists.

## 5. Simplified rules

WordCircuit Arena uses an 11×11 board, but no per-player rack/bag. This keeps the project focused on board rules, cross-word scoring, network updates and persistence. The user interface makes that rule explicit, and the README distinguishes the prototype from commercial games. A future iteration could implement racks and skill-based matchmaking.

## 6. Threat model boundaries

Seat bearer tokens are random, never returned through public GET endpoints and stored as hashes in SQLite. An invite-link holder can see the public board and, if a seat is open, join it. This intentionally leaves account registration and private rooms out of scope. Before public hosting, add authenticated users, rate limits, HTTPS, visibility controls and audit logging.
