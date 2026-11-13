using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

[TestFixture]
public class TournamentRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);

    private static CreateTournamentDto ValidTournament() => new()
    {
        Name = "Copenhagen Weekly",
        OrganizerId = 1,
        FormatId = "standard",
        StartTime = Now.AddDays(7),
        MaxPlayers = 8
    };

    [Test]
    public void Create_ValidTournament_HasNoError()
    {
        Assert.That(TournamentRules.CheckCreate(ValidTournament(), Now), Is.Null);
    }

    [TestCase(-4)]
    [TestCase(0)]
    [TestCase(1)]
    public void Create_FewerThanTwoPlayers_IsRejected(int maxPlayers)
    {
        var request = ValidTournament();
        request.MaxPlayers = maxPlayers;
        Assert.That(TournamentRules.CheckCreate(request, Now), Is.Not.Null);
    }

    // Swiss: any number from 2 is fine, not only powers of two
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(128)]
    public void Create_AnyPlayerCountFromTwo_IsAllowed(int maxPlayers)
    {
        var request = ValidTournament();
        request.MaxPlayers = maxPlayers;
        Assert.That(TournamentRules.CheckCreate(request, Now), Is.Null);
    }

    [Test]
    public void Create_StartTimeInThePast_IsRejected()
    {
        var request = ValidTournament();
        request.StartTime = Now.AddHours(-1);
        Assert.That(TournamentRules.CheckCreate(request, Now), Is.Not.Null);
    }

    [Test]
    public void Create_EmptyName_IsRejected()
    {
        var request = ValidTournament();
        request.Name = "  ";
        Assert.That(TournamentRules.CheckCreate(request, Now), Is.Not.Null);
    }

    [Test]
    public void Status_RegistrationToRunning_IsAllowed()
    {
        var request = new UpdateTournamentStatusDto { Status = "RUNNING" };
        Assert.That(TournamentRules.CheckStatusChange("REGISTRATION", request), Is.Null);
    }

    [Test]
    public void Status_RunningToFinishedWithWinner_IsAllowed()
    {
        var request = new UpdateTournamentStatusDto { Status = "FINISHED", WinnerId = 2 };
        Assert.That(TournamentRules.CheckStatusChange("RUNNING", request), Is.Null);
    }

    [Test]
    public void Status_FinishedWithoutWinner_IsRejected()
    {
        var request = new UpdateTournamentStatusDto { Status = "FINISHED" };
        Assert.That(TournamentRules.CheckStatusChange("RUNNING", request), Is.Not.Null);
    }

    [TestCase("REGISTRATION", "FINISHED")]  // skips RUNNING
    [TestCase("RUNNING", "REGISTRATION")]   // goes back
    [TestCase("FINISHED", "RUNNING")]       // goes back
    [TestCase("RUNNING", "RUNNING")]        // no change
    public void Status_NotForwardOneStep_IsRejected(string current, string next)
    {
        var request = new UpdateTournamentStatusDto { Status = next, WinnerId = next == "FINISHED" ? 2 : null };
        Assert.That(TournamentRules.CheckStatusChange(current, request), Is.Not.Null);
    }

    [Test]
    public void Status_WinnerWhileStillRunning_IsRejected()
    {
        var request = new UpdateTournamentStatusDto { Status = "RUNNING", WinnerId = 2 };
        Assert.That(TournamentRules.CheckStatusChange("REGISTRATION", request), Is.Not.Null);
    }

    [Test]
    public void Status_UnknownValue_IsRejected()
    {
        var request = new UpdateTournamentStatusDto { Status = "CANCELLED" };
        Assert.That(TournamentRules.CheckStatusChange("REGISTRATION", request), Is.Not.Null);
    }
}
