# Development roadmap

## Included in this prototype
- Interactive 11×11 word-placement board, scoring and cross-word validation
- Two-player multiplayer rooms with WebSocket notifications and optimistic SQLite version checks
- Deterministic rule-based opponent and room invitation links
- xUnit test source, GitHub Actions build/test workflow, Dockerfile

## Priorities for future contributions
1. Run and confirm a successful .NET build and xUnit suite in GitHub Actions.
2. Expand the demo word list using a properly licensed dictionary.
3. Implement player tile racks and a bag, and handle exchanging tiles.
4. Add HTTP/WebSocket integration and concurrency tests.
5. Add server-side rate limits, authentication, logging, metrics and production deployment.
6. Improve keyboard accessibility and responsive mobile layouts.

These are planned features, not current capabilities.
