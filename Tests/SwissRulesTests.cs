using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

// R-31: Swiss pairing and standings
[TestFixture]
public class SwissRulesTests
{
    private static RegistrationDto Player(long userId, int wins = 0, int losses = 0, int draws = 0,
        bool withdrawn = false) => new()
    {
        TournamentId = 1,
        UserId = userId,
        DeckId = userId,
        Wins = wins,
        Losses = losses,
        Draws = draws,
        Withdrawn = withdrawn
    };

    private static MatchDto Finished(long player1, long? player2, long? winner) => new()
    {
        Player1Id = player1,
        Player2Id = player2,
        WinnerId = winner,
        Status = player2 is null ? RoundRules.Bye : RoundRules.Finished
    };

    private static RoundDto Round(int number, params MatchDto[] matches) => new()
    {
        RoundNumber = number,
        Status = RoundRules.Finished,
        Matches = matches.ToList()
    };

    private static List<SwissRules.Pairing> PairFresh(List<RegistrationDto> players, List<RoundDto> rounds, int seed = 7) =>
        SwissRules.Pair(SwissRules.Standings(players, rounds), rounds, new Random(seed));

    // ── Standings ──

    [Test]
    public void Points_WinIsThree_DrawIsOne()
    {
        Assert.That(SwissRules.Points(Player(1, wins: 2, losses: 1, draws: 1)), Is.EqualTo(7));
    }

    [Test]
    public void Standings_AreOrderedByPoints()
    {
        var players = new List<RegistrationDto> { Player(1, wins: 1), Player(2, wins: 3), Player(3, wins: 2) };

        var standings = SwissRules.Standings(players, []);

        Assert.That(standings.Select(s => s.UserId), Is.EqualTo(new long[] { 2, 3, 1 }));
        Assert.That(standings.Select(s => s.Rank), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Standings_SamePoints_TheOneWhoPlayedStrongerOpponentsIsAhead()
    {
        // 1 and 2 both have 3 points; 1 beat player 3 (3 points), 2 beat player 4 (0 points)
        var players = new List<RegistrationDto>
        {
            Player(1, wins: 1, losses: 1), Player(2, wins: 1, losses: 1),
            Player(3, wins: 1, losses: 1), Player(4, losses: 2)
        };
        var rounds = new List<RoundDto> { Round(1, Finished(1, 3, 1), Finished(2, 4, 2)) };

        var standings = SwissRules.Standings(players, rounds);

        Assert.That(standings[0].UserId, Is.EqualTo(1));
        Assert.That(standings[0].OpponentPoints, Is.GreaterThan(standings.Single(s => s.UserId == 2).OpponentPoints));
    }

    [Test]
    public void Standings_KeepWithdrawnPlayers()
    {
        var players = new List<RegistrationDto> { Player(1, wins: 1), Player(2, withdrawn: true) };

        var standings = SwissRules.Standings(players, []);

        Assert.That(standings, Has.Count.EqualTo(2));
        Assert.That(standings.Single(s => s.UserId == 2).Withdrawn, Is.True);
    }

    // ── Pairing ──

    [Test]
    public void FirstRound_EveryoneIsPairedOnce()
    {
        var players = Enumerable.Range(1, 8).Select(i => Player(i)).ToList();

        var pairings = PairFresh(players, []);

        var paired = pairings.SelectMany(p => new[] { p.Player1Id, p.Player2Id!.Value }).ToList();
        Assert.That(pairings, Has.Count.EqualTo(4));
        Assert.That(paired, Is.EquivalentTo(Enumerable.Range(1, 8).Select(i => (long)i)));
    }

    [Test]
    public void TableNumbers_StartAtOne()
    {
        var players = Enumerable.Range(1, 6).Select(i => Player(i)).ToList();

        var pairings = PairFresh(players, []);

        Assert.That(pairings.Select(p => p.TableNumber), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void OddNumberOfPlayers_OneByeOnTheLastTable()
    {
        var players = Enumerable.Range(1, 5).Select(i => Player(i)).ToList();

        var pairings = PairFresh(players, []);

        Assert.That(pairings.Count(p => p.Player2Id is null), Is.EqualTo(1));
        Assert.That(pairings[^1].Player2Id, Is.Null);
    }

    [Test]
    public void Bye_GoesToTheLowestRankedPlayerWithoutABye()
    {
        // player 5 is last but already had a bye in round 1, so player 4 gets it (UC8 3a)
        var standings = Enumerable.Range(1, 5)
            .Select(i => new StandingDto { Rank = i, UserId = i })
            .ToList();
        var rounds = new List<RoundDto>
        {
            Round(1, Finished(1, 3, 1), Finished(2, 4, 2), Finished(5, null, 5))
        };

        var pairings = SwissRules.Pair(standings, rounds, new Random(1));

        Assert.That(pairings.Single(p => p.Player2Id is null).Player1Id, Is.EqualTo(4));
    }

    [Test]
    public void LaterRound_NobodyPlaysTheSameOpponentTwice()
    {
        var players = new List<RegistrationDto>
        {
            Player(1, wins: 1), Player(2, wins: 1), Player(3, losses: 1), Player(4, losses: 1)
        };
        // 1 beat 3 and 2 beat 4. By score 1 meets 2, and 3 meets 4: no rematch.
        var rounds = new List<RoundDto> { Round(1, Finished(1, 3, 1), Finished(2, 4, 2)) };

        var pairings = PairFresh(players, rounds);

        Assert.That(pairings.Select(p => Key(p.Player1Id, p.Player2Id!.Value)),
            Is.EquivalentTo(new[] { (1L, 2L), (3L, 4L) }));
    }

    [Test]
    public void LaterRound_ARematchMovesAPlayerToTheNextScoreGroup()
    {
        // 1 and 2 are on top but already met, so 1 plays 3 instead (UC8 3b)
        var players = new List<RegistrationDto>
        {
            Player(1, wins: 2), Player(2, wins: 1, draws: 1), Player(3, wins: 1, losses: 1), Player(4, losses: 2)
        };
        var rounds = new List<RoundDto>
        {
            Round(1, Finished(1, 2, null), Finished(3, 4, 3)),
            Round(2, Finished(1, 4, 1), Finished(2, 3, null))
        };

        var pairings = PairFresh(players, rounds);
        var pairs = pairings.Select(p => Key(p.Player1Id, p.Player2Id!.Value)).ToList();

        Assert.That(pairs, Does.Not.Contain((1L, 2L)));
        Assert.That(pairs, Does.Not.Contain((1L, 4L)));
        Assert.That(pairs, Does.Not.Contain((3L, 4L)));
        Assert.That(pairs, Does.Not.Contain((2L, 3L)));
    }

    [Test]
    public void WithdrawnPlayers_AreNotPaired()
    {
        var players = new List<RegistrationDto> { Player(1), Player(2), Player(3, withdrawn: true) };

        var pairings = PairFresh(players, []);

        Assert.That(pairings, Has.Count.EqualTo(1));
        Assert.That(pairings.SelectMany(p => new[] { p.Player1Id, p.Player2Id }), Does.Not.Contain(3L));
    }

    [Test]
    public void EveryoneAlreadyMet_StillPairsEveryone()
    {
        var players = new List<RegistrationDto> { Player(1, wins: 1), Player(2, losses: 1) };
        var rounds = new List<RoundDto> { Round(1, Finished(1, 2, 1)) };

        var pairings = PairFresh(players, rounds);

        Assert.That(pairings, Has.Count.EqualTo(1));
    }

    [TestCase(2, 1)]
    [TestCase(8, 3)]
    [TestCase(9, 4)]
    [TestCase(32, 5)]
    public void RecommendedRounds_IsEnoughForOnePerfectRecord(int players, int rounds)
    {
        Assert.That(SwissRules.RecommendedRounds(players), Is.EqualTo(rounds));
    }

    private static (long, long) Key(long a, long b) => a < b ? (a, b) : (b, a);
}
