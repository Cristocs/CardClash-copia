# TcgManagerApp

TCG Tournament System for SEP3 (VIA Engineering), Group 5.

## Architecture

| Tier | Project | Technology | Port |
|------|---------|------------|------|
| T1 – Client | `BlazorApp1` | Blazor (C#, .NET 10) | 5114 |
| T2 – Logic server | `TCGLogicServer` | ASP.NET Core Web API (C#) | 5100 |
| T3 – Data server | `TCGDataServerJava` | Java Spring Boot, gRPC, JPA | 5203 (gRPC) |
| Database | Supabase | PostgreSQL | – |

T1 calls T2 through REST, T2 calls T3 through gRPC, and only T3 talks to the database.
The gRPC contract is in the `Protos` folder and is shared by T2 and T3.

Other folders:
- `TCG.Shared` – models and DTOs shared by T1 and T2
- `Tests` – NUnit tests for T2
- `Demo-Decks` – example decks in JSON for testing deck validation

## Requirements

- .NET 10 SDK
- JDK 25
- The Supabase database password (ask the group)

## Database (only once)

In the Supabase SQL Editor, run these files from `TCGDataServerJava/db` in this order:

1. `schema.sql` – all the tables
2. `formats.sql` – the Standard format
3. `cards.sql` – the card catalogue
4. `seed.sql` – test data: users, decks, two tournaments, matchmaking and trades

Every test user has the password `password123`. `organizer` is the admin; `ash`, `misty`, `brock`, `dawn`, `gary` and `serena` are normal users.

## Setup (only once)

Create the file `TCGDataServerJava/src/main/resources/secrets.properties` with:

```
spring.datasource.password=<password>
```

This file is in `.gitignore`. Never commit it.

## Run order

Start the tiers in this order, each one in its own terminal, and wait until each one is running before starting the next.

1. **T3 – Java data server**
   ```
   cd TCGDataServerJava
   .\mvnw.cmd spring-boot:run
   ```
   (on Mac/Linux: `./mvnw spring-boot:run`)

2. **T2 – Logic server**
   ```
   dotnet run --project TCGLogicServer
   ```

3. **T1 – Blazor client**
   ```
   dotnet run --project BlazorApp1
   ```
   Open http://localhost:5114 in the browser.

## Trying the API without the client

The `.http` files in `TCGLogicServer` (`users`, `decks`, `tournament`, `listings`, `trades`, `matchmaking`, `formats`) can be run from Rider with T3 and T2 running. They use the ids from a fresh `seed.sql`.

## Tests

```
dotnet test
```

The tests in `DataServerConnectionTests` are skipped by default because they need T3 running. Start T3 first and then run them by hand.