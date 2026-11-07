# Protos: the gRPC contract between T2 (C#) and T3 (Java)

Both servers generate their code from the files in this folder. Java picks up every `.proto` here automatically (`protobuf-maven-plugin` in `TCGDataServerJava/pom.xml`). C# picks them up through the wildcard in `TCGLogicServer/TCGLogicServer.csproj`.

## Files and owners

| File | Service | Slices |
|------|---------|--------|
| `common.proto` | shared `Empty`, `IdRequest` | all |
| `card_service.proto` | `CardService` | PoC (done) |
| `user_service.proto` | `UserService` | S1-07 Angel |
| `collection_service.proto` | `CollectionService` | S1-08 Cristobal |
| `deck_service.proto` | `DeckService` | S1-09 Claudiu |
| `tournament_service.proto` | `TournamentService` | S1-10 Ania, S1-11 Claudiu, S1-12 Angel |
| `trade_service.proto` | `TradeService` | S1-13 Cristobal, S1-14 Claudiu, S1-15 Ania |

All RPCs for this sprint are already defined. Slice owners implement them in T3 and call them from T2. **Don't change a `.proto` in a slice PR**; if something is missing, raise it first, because the other tier depends on it.

## Conventions

- **One file per service:** `<thing>_service.proto`, package `tcg.<things>`, and the same three options in every file:
  ```proto
  option csharp_namespace = "TCG.Grpc";
  option java_multiple_files = true;
  option java_package = "dk.via.tcg.grpc";
  ```
- **Message names must be unique across all files.** Every file ends up in the same C# namespace and Java package.
- **Naming:**
  - RPC verbs: `Create`, `Get`, `List`, `Update`, `Set`.
  - An RPC's input is `XRequest` and its output `XResponse`. Lists return `ListXsResponse` with a `repeated` field.
  - Nested messages used inside others end in `Message` (`DeckEntryMessage`), so they don't clash with the `TCG.Shared` models (`DeckEntry`).
  - Field names in `snake_case`; they become `CardId` in C# and `getCardId()` in Java.
- **Ids:** `int64` for auto-numbered database ids (users, decks, tournaments, trades). `string` for `card`, `format` and `game` ids (`"me5-48"`, `"standard"`, `"pokemon"`).
- **One-id RPCs** take `tcg.common.IdRequest`; the comment above the RPC says what the id is (user, tournament…).
- **Nullable columns** use `optional`, which gives `HasWinnerId` in C# and `hasWinnerId()` in Java. Exception: `card_service.proto` (PoC) sends `""` for no regulation mark.
- **Timestamps** are ISO-8601 UTC strings: `2026-11-07T18:00:00Z`. Java: `Instant.toString()` / `Instant.parse()`. C#: `DateTimeOffset.Parse(..., CultureInfo.InvariantCulture)`.
- **Money** is a decimal string: `"12.50"`. Java: `new BigDecimal(s)`. C#: `decimal.Parse(s, CultureInfo.InvariantCulture)`.
- **Status and type fields** are strings with exactly the values the database allows (`REGISTRATION`, `HAVE`…), listed in a comment next to the field.
- **Never renumber or reuse a field number.** Add new fields with the next free number.
- **`password_hash`** only travels between T2 and T3. T2 never forwards it to T1.
