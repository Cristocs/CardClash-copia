using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

// R-32: rounds, results and ending a tournament
[TestFixture]
public class RoundRulesTests
{
    private static TournamentDto Tournament(string status) => new()
    {
        Id = 1,
        Name = "Copenhagen Weekly",
        FormatId = "standard",
        MaxPlayers = 8,
        Status = status
    };

    private static List<RegistrationDto> Players(int count) =>
        Enumerable.Range(1, count).Select(i => new RegistrationDto { TournamentId = 1, UserId = i }).ToList();

    private static MatchDto Match(int table, string status) => new()
    {
        Id = table,
        TableNumber = table,
        Player1Id = 1,
        Player2Id = 2,
        Status = status
    };

    private static RoundDto Round(int number, string status, params MatchDto[] matches) => new()
    {
        RoundNumber = number,
        Status = status,
        Matches = matches.ToList()
    };

    private static UserDto User(long id, string role = UserRules.User) => new() { Id = id, Role = role };

    // ── Starting a round (UC8) ──

    [Test]
    public void StartRound_FirstRoundWithEnoughPlayers_IsAllowed()
    {
        Assert.That(RoundRules.CheckCanStartRound(Tournament(TournamentRules.Registration), Players(4), []), Is.Null);
    }

    [Test]
    public void StartRound_OnePlayer_IsRejected()
    {
        Assert.That(RoundRules.CheckCanStartRound(Tournament(TournamentRules.Registration), Players(1), []), Is.Not.Null);
    }

    [Test]
    public void StartRound_FinishedTournament_IsRejected()
    {
        Assert.That(RoundRules.CheckCanStartRound(Tournament(TournamentRules.Finished), Players(4), []), Is.Not.Null);
    }

    [Test]
    public void StartRound_MissingResult_NamesTheTable()
    {
        var rounds = new List<RoundDto>
        {
            Round(1, RoundRules.Running, Match(1, RoundRules.Finished), Match(2, RoundRules.Pending))
        };

        var error = RoundRules.CheckCanStartRound(Tournament(TournamentRules.Running), Players(4), rounds);

        Assert.That(error, Does.Contain("table 2"));
    }

    [Test]
    public void StartRound_AllResultsIn_IsAllowed()
    {
        var rounds = new List<RoundDto>
        {
            Round(1, RoundRules.Running, Match(1, RoundRules.Finished), Match(2, RoundRules.Bye))
        };

        Assert.That(RoundRules.CheckCanStartRound(Tournament(TournamentRules.Running), Players(3), rounds), Is.Null);
    }

    // ── Results (UC9) ──

    [TestCase(2, 0)]
    [TestCase(2, 1)]
    [TestCase(1, 1)]
    [TestCase(0, 2)]
    public void Result_BestOfThree_IsValid(int player1Wins, int player2Wins)
    {
        var result = new MatchResultDto { UserId = 1, Player1Wins = player1Wins, Player2Wins = player2Wins };
        Assert.That(RoundRules.CheckResult(result), Is.Null);
    }

    [TestCase(3, 0)]
    [TestCase(-1, 2)]
    [TestCase(2, 2)]
    public void Result_ImpossibleScore_IsRejected(int player1Wins, int player2Wins)
    {
        var result = new MatchResultDto { UserId = 1, Player1Wins = player1Wins, Player2Wins = player2Wins };
        Assert.That(RoundRules.CheckResult(result), Is.Not.Null);
    }

    [Test]
    public void Winner_MoreGamesWins_SameIsADraw()
    {
        var match = Match(1, RoundRules.Pending);

        Assert.That(RoundRules.Winner(match, new MatchResultDto { Player1Wins = 2, Player2Wins = 1 }), Is.EqualTo(1));
        Assert.That(RoundRules.Winner(match, new MatchResultDto { Player1Wins = 0, Player2Wins = 2 }), Is.EqualTo(2));
        Assert.That(RoundRules.Winner(match, new MatchResultDto { Player1Wins = 1, Player2Wins = 1 }), Is.Null);
    }

    [Test]
    public void Report_PlayerInTheMatch_IsAllowed()
    {
        Assert.That(RoundRules.CheckCanReport(Match(1, RoundRules.Pending), User(2)), Is.Null);
    }

    [Test]
    public void Report_OtherPlayer_IsRejected()
    {
        Assert.That(RoundRules.CheckCanReport(Match(1, RoundRules.Pending), User(7)), Is.Not.Null);
    }

    [Test]
    public void Report_Admin_CanEnterAnyResult()
    {
        Assert.That(RoundRules.CheckCanReport(Match(1, RoundRules.Pending), User(9, UserRules.Admin)), Is.Null);
    }

    [Test]
    public void Report_MatchWithResult_IsRejected()
    {
        var match = Match(1, RoundRules.Finished);
        Assert.That(RoundRules.CheckMatchOpen(match, Round(1, RoundRules.Running, match)), Is.Not.Null);
    }

    [Test]
    public void Report_Bye_IsRejected()
    {
        var match = Match(1, RoundRules.Bye);
        Assert.That(RoundRules.CheckMatchOpen(match, Round(1, RoundRules.Running, match)), Is.Not.Null);
    }

    // ── Ending a tournament (UC10) ──

    [Test]
    public void Finish_LastRoundComplete_IsAllowed()
    {
        var rounds = new List<RoundDto> { Round(1, RoundRules.Running, Match(1, RoundRules.Finished)) };
        Assert.That(RoundRules.CheckCanFinish(Tournament(TournamentRules.Running), rounds), Is.Null);
    }

    [Test]
    public void Finish_NoRoundsPlayed_IsRejected()
    {
        Assert.That(RoundRules.CheckCanFinish(Tournament(TournamentRules.Running), []), Is.Not.Null);
    }

    [Test]
    public void Finish_MissingResult_IsRejected()
    {
        var rounds = new List<RoundDto> { Round(1, RoundRules.Running, Match(1, RoundRules.Pending)) };
        Assert.That(RoundRules.CheckCanFinish(Tournament(TournamentRules.Running), rounds), Is.Not.Null);
    }

    [Test]
    public void Finish_TournamentNotRunning_IsRejected()
    {
        Assert.That(RoundRules.CheckCanFinish(Tournament(TournamentRules.Registration), []), Is.Not.Null);
    }
}
