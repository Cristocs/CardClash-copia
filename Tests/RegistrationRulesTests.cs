using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

// UC7 Withdraw from tournament + the free spot it leaves (R-35)
[TestFixture]
public class RegistrationRulesTests
{
    private static TournamentDto Tournament(string status, int maxPlayers = 4) => new()
    {
        Id = 1, Name = "Test cup", OrganizerId = 1, FormatId = "standard",
        StartTime = DateTimeOffset.UtcNow.AddDays(7), MaxPlayers = maxPlayers, Status = status
    };

    private static RegistrationDto Player(long userId, bool withdrawn = false) =>
        new() { TournamentId = 1, UserId = userId, DeckId = userId, Withdrawn = withdrawn };

    [TestCase("REGISTRATION")]
    [TestCase("RUNNING")]   // 2a: after the start you can still leave, your results stay
    public void Withdraw_RegisteredPlayer_IsAllowed(string status)
    {
        var error = RegistrationRules.CheckWithdraw(Tournament(status), [Player(2), Player(3)], 2);
        Assert.That(error, Is.Null);
    }

    [Test]
    public void Withdraw_FinishedTournament_IsRejected()
    {
        var error = RegistrationRules.CheckWithdraw(Tournament("FINISHED"), [Player(2)], 2);
        Assert.That(error, Is.Not.Null);
    }

    [Test]
    public void Withdraw_NotRegistered_IsRejected()
    {
        var error = RegistrationRules.CheckWithdraw(Tournament("REGISTRATION"), [Player(2)], 5);
        Assert.That(error, Does.Contain("not registered"));
    }

    [Test]
    public void Withdraw_AlreadyWithdrawn_IsRejected()
    {
        var error = RegistrationRules.CheckWithdraw(Tournament("RUNNING"), [Player(2, withdrawn: true)], 2);
        Assert.That(error, Does.Contain("already withdrawn"));
    }

    [Test]
    public void Register_SpotFreedByWithdrawnPlayer_IsAllowed()
    {
        // full on paper (2 of 2), but one of them withdrew, so there is a free spot again
        var registrations = new List<RegistrationDto> { Player(2), Player(3, withdrawn: true) };
        var error = RegistrationRules.CheckOpen(Tournament("REGISTRATION", maxPlayers: 2), registrations, 4);
        Assert.That(error, Is.Null);
    }

    [Test]
    public void Register_FullWithActivePlayers_IsRejected()
    {
        var registrations = new List<RegistrationDto> { Player(2), Player(3) };
        var error = RegistrationRules.CheckOpen(Tournament("REGISTRATION", maxPlayers: 2), registrations, 4);
        Assert.That(error, Is.EqualTo("The tournament is full"));
    }
}
