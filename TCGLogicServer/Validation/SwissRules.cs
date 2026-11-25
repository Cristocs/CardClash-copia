using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// R-31: Swiss pairing and standings (UC8, UC10). T3 only stores rounds and results, the logic lives here.
// Nobody is knocked out: everyone who has not withdrawn is paired every round.
public static class SwissRules
{
    public const int WinPoints = 3;     // a bye counts as a win
    public const int DrawPoints = 1;

    // when this many tries are not enough to avoid every rematch, we pair in order instead
    private const int MaxPairingTries = 100_000;

    // One pairing for the next round. Player2Id null = a bye.
    public record Pairing(int TableNumber, long Player1Id, long? Player2Id);

    public static int Points(RegistrationDto registration) =>
        registration.Wins * WinPoints + registration.Draws * DrawPoints;

    // How many rounds a tournament usually has: enough for one player to end with a perfect record
    public static int RecommendedRounds(int players) =>
        players < 2 ? 0 : (int)Math.Ceiling(Math.Log2(players));

    // Standings (UC10): points first, then the points of everyone they played (tiebreaker),
    // then wins, then the user id so the order never changes between two calls.
    // Withdrawn players stay in the list with their results so far.
    public static List<StandingDto> Standings(List<RegistrationDto> registrations, List<RoundDto> rounds,
        Dictionary<long, string>? usernames = null)
    {
        var points = registrations.ToDictionary(r => r.UserId, Points);
        var opponents = FinishedOpponents(rounds);

        var standings = registrations
            .Select(r => new StandingDto
            {
                UserId = r.UserId,
                Username = usernames is not null && usernames.TryGetValue(r.UserId, out var name) ? name : "",
                Points = points[r.UserId],
                Wins = r.Wins,
                Losses = r.Losses,
                Draws = r.Draws,
                OpponentPoints = opponents.TryGetValue(r.UserId, out var played)
                    ? played.Sum(o => points.GetValueOrDefault(o))
                    : 0,
                Withdrawn = r.Withdrawn
            })
            .OrderByDescending(s => s.Points)
            .ThenByDescending(s => s.OpponentPoints)
            .ThenByDescending(s => s.Wins)
            .ThenBy(s => s.UserId)
            .ToList();

        for (var i = 0; i < standings.Count; i++)
            standings[i].Rank = i + 1;

        return standings;
    }

    // UC8: pairs everyone who has not withdrawn.
    // Round 1 (1b): random, since everyone has zero points.
    // Later rounds: in standings order, so players with the same score meet, and nobody plays
    // the same opponent twice (3b: if two players already met, one of them moves to the next score group).
    // Odd number of players (3a): the lowest-ranked player who has not had a bye yet gets one.
    public static List<Pairing> Pair(List<StandingDto> standings, List<RoundDto> rounds, Random random)
    {
        var players = standings
            .Where(s => !s.Withdrawn)
            .OrderBy(s => s.Rank)
            .Select(s => s.UserId)
            .ToList();

        if (rounds.Count == 0)
            Shuffle(players, random);

        long? byePlayer = null;
        if (players.Count % 2 == 1)
        {
            var hadBye = ByePlayers(rounds);
            var withoutBye = players.Where(p => !hadBye.Contains(p)).ToList();
            byePlayer = withoutBye.Count > 0 ? withoutBye[^1] : players[^1];
            players.Remove(byePlayer.Value);
        }

        var tries = 0;
        var pairs = PairWithoutRematches(players, PlayedPairs(rounds), ref tries) ?? PairInOrder(players);

        var pairings = pairs
            .Select((pair, index) => new Pairing(index + 1, pair.Player1, pair.Player2))
            .ToList();

        // the bye always gets the last table number
        if (byePlayer is not null)
            pairings.Add(new Pairing(pairings.Count + 1, byePlayer.Value, null));

        return pairings;
    }

    // Takes the highest player left and tries the next ones in order until a pairing works for everybody.
    // Returns null if there is no way without a rematch.
    private static List<(long Player1, long Player2)>? PairWithoutRematches(List<long> players,
        HashSet<(long, long)> played, ref int tries)
    {
        if (players.Count == 0)
            return [];

        var first = players[0];
        for (var i = 1; i < players.Count; i++)
        {
            if (++tries > MaxPairingTries)
                return null;

            var other = players[i];
            if (played.Contains(Key(first, other)))
                continue;

            var index = i;
            var rest = players.Where((_, j) => j != 0 && j != index).ToList();
            var restPairs = PairWithoutRematches(rest, played, ref tries);
            if (restPairs is not null)
            {
                restPairs.Insert(0, (first, other));
                return restPairs;
            }
        }
        return null;
    }

    // Last resort, when every option has a rematch (e.g. more rounds than players allow)
    private static List<(long Player1, long Player2)> PairInOrder(List<long> players)
    {
        var pairs = new List<(long Player1, long Player2)>();
        for (var i = 0; i + 1 < players.Count; i += 2)
            pairs.Add((players[i], players[i + 1]));
        return pairs;
    }

    // every pair of players that already met (or is meeting now), in any round
    private static HashSet<(long, long)> PlayedPairs(List<RoundDto> rounds) =>
        rounds.SelectMany(r => r.Matches)
            .Where(m => m.Player2Id is not null)
            .Select(m => Key(m.Player1Id, m.Player2Id!.Value))
            .ToHashSet();

    private static HashSet<long> ByePlayers(List<RoundDto> rounds) =>
        rounds.SelectMany(r => r.Matches)
            .Where(m => m.Player2Id is null)
            .Select(m => m.Player1Id)
            .ToHashSet();

    // opponents each player has a result against (byes and unplayed matches don't count)
    private static Dictionary<long, List<long>> FinishedOpponents(List<RoundDto> rounds)
    {
        var opponents = new Dictionary<long, List<long>>();
        foreach (var match in rounds.SelectMany(r => r.Matches))
        {
            if (match.Player2Id is null || match.Status != RoundRules.Finished)
                continue;

            var player1 = match.Player1Id;
            var player2 = match.Player2Id.Value;
            AddOpponent(opponents, player1, player2);
            AddOpponent(opponents, player2, player1);
        }
        return opponents;
    }

    private static void AddOpponent(Dictionary<long, List<long>> opponents, long player, long opponent)
    {
        if (!opponents.ContainsKey(player))
            opponents[player] = [];
        opponents[player].Add(opponent);
    }

    // (3, 5) and (5, 3) are the same pairing
    private static (long, long) Key(long a, long b) => a < b ? (a, b) : (b, a);

    private static void Shuffle(List<long> players, Random random)
    {
        for (var i = players.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (players[i], players[j]) = (players[j], players[i]);
        }
    }
}
