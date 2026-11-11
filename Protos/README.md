# Protos: the gRPC contract between T2 (C#) and T3 (Java)

Both servers generate their code from the files in this folder. Java picks up every `.proto` here automatically (`protobuf-maven-plugin` in `TCGDataServerJava/pom.xml`). C# picks them up through the wildcard in `TCGLogicServer/TCGLogicServer.csproj`.

## Files and owners

| File | Service | Owners |
|------|---------|--------|
| `common.proto` | shared `Empty`, `IdRequest` | all |
| `card_service.proto` | `CardService`: cards + format management (UC3) | Ania (formats) |
| `user_service.proto` | `UserService`: users with a role | Angel (#41) |
| `deck_service.proto` | `DeckService` | Claudiu |
| `tournament_service.proto` | `TournamentService`: Swiss tournaments, registrations, rounds, matches | Ania (tournament), Claudiu (registration), Angel (rounds + matches, #46) |
| `trade_service.proto` | `TradeService`: card-for-card listings and trades | Cristobal (listings), Claudiu (trades, #48) |
| `matchmaking_service.proto` | `MatchmakingService`: availability, opponents, match requests | Cristobal (availability), Ania (requests), Angel (find opponents) |

**Proto changes go in their own PR, never inside a slice PR**, because both tiers depend on them. If something is missing, raise it first.

## Conventions

- **One file per service:** `<thing>_service.proto`, package `tcg.<thing>`, and the same three options in every file:
  ```proto
  option csharp_namespace = "TCG.Grpc";
  option java_multiple_files = true;
  option java_package = "dk.via.tcg.grpc";
  ```
- **Message names must be unique across all files.** Every file ends up in the same C# namespace and Java package.
- **Naming:**
  - RPC verbs: `Create`, `Get`, `List`, `Update`, `Set`, plus a few verbs from the use cases (`Withdraw`, `Confirm`, `Find`, `Send`, `Answer`).
  - An RPC's input is `XRequest` and its output `XResponse`. Lists return a response with a `repeated` field.
  - Nested messages used inside others end in `Message` (`DeckEntryMessage`), so they don't clash with the `TCG.Shared` models.
  - Field names in `snake_case`; they become `CardId` in C# and `getCardId()` in Java.
- **Ids:** `int64` for auto-numbered database ids (users, decks, tournaments, trades, requests). `string` for `card` and `format` ids (`"me5-48"`, `"standard"`).
- **One-id RPCs** take `tcg.common.IdRequest`; the comment above the RPC says what the id is.
- **Nullable columns** use `optional`, which gives `HasWinnerId` in C# and `hasWinnerId()` in Java. Exception: `CardResponse.regulation_mark` sends `""` for no mark.
- **Timestamps** are ISO-8601 UTC strings: `2026-11-07T18:00:00Z`. Java: `Instant.toString()` / `Instant.parse()`. C#: `DateTimeOffset.Parse(..., CultureInfo.InvariantCulture)`.
- **Status fields** are strings with exactly the values the database allows (`REGISTRATION`, `PENDING`…), listed in a comment next to the field.
- **Rules live in T2.** T3 only does bookkeeping that must happen in the same transaction (a match result updating both records, both confirmations completing a trade).
- **Never renumber or reuse a field number.** When a field is removed, add `reserved <number>;` and `reserved "<name>";` so nobody reuses it by accident.
- **`password_hash`** only travels between T2 and T3. T2 never forwards it to T1.
