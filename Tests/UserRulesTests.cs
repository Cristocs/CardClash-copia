using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

// R-34: register, log in and roles (UC1, UC2) + R-39 format rules (UC3)
[TestFixture]
public class UserRulesTests
{
    private static RegisterUserDto ValidUser() => new()
    {
        Username = "ania",
        Email = "ania@test.dk",
        Password = "password123"
    };

    [Test]
    public void Register_ValidUser_HasNoError()
    {
        Assert.That(UserRules.CheckRegister(ValidUser()), Is.Null);
    }

    [TestCase("ab")]
    [TestCase("")]
    [TestCase("has space")]
    [TestCase("a_username_that_is_way_too_long_for_it")]
    public void Register_BadUsername_IsRejected(string username)
    {
        var request = ValidUser();
        request.Username = username;
        Assert.That(UserRules.CheckRegister(request), Is.Not.Null);
    }

    [TestCase("no-at-sign")]
    [TestCase("@test.dk")]
    [TestCase("ania@")]
    public void Register_BadEmail_IsRejected(string email)
    {
        var request = ValidUser();
        request.Email = email;
        Assert.That(UserRules.CheckRegister(request), Is.Not.Null);
    }

    [Test]
    public void Register_ShortPassword_IsRejected()
    {
        // UC1 2a: the password is too short
        var request = ValidUser();
        request.Password = "short";
        Assert.That(UserRules.CheckRegister(request), Is.Not.Null);
    }

    [Test]
    public void Login_EmptyFields_AreRejected()
    {
        Assert.That(UserRules.CheckLogin(new LoginDto { Username = "", Password = "" }), Is.Not.Null);
    }

    [Test]
    public void OnlyAdmins_PassTheAdminCheck()
    {
        Assert.That(UserRules.CheckIsAdmin(new UserDto { Role = UserRules.Admin }), Is.Null);
        Assert.That(UserRules.CheckIsAdmin(new UserDto { Role = UserRules.User }), Is.Not.Null);
    }

    [Test]
    public void SeedPassword_MatchesTheSeedHash()
    {
        // every user in db/seed.sql has the password "password123"
        const string seedHash = "$2b$10$3hBRryq00gF.cwIIhp8N..ZN56L66kBaebfRnMoTVvOWco4/mf37K";
        Assert.That(BCrypt.Net.BCrypt.Verify("password123", seedHash), Is.True);
        Assert.That(BCrypt.Net.BCrypt.Verify("wrong-password", seedHash), Is.False);
    }

    // ── Formats (UC3) ──

    private static SaveFormatDto ValidFormat() => new()
    {
        UserId = 1,
        Id = "expanded",
        DeckSize = 60,
        MaxCopies = 4,
        MaxAceSpec = 1,
        LegalMarks = ["F", "G", "H"]
    };

    [Test]
    public void Format_Valid_HasNoError()
    {
        Assert.That(FormatRules.CheckFormat(ValidFormat()), Is.Null);
    }

    [Test]
    public void Format_ZeroDeckSize_IsRejected()
    {
        var request = ValidFormat();
        request.DeckSize = 0;
        Assert.That(FormatRules.CheckFormat(request), Is.Not.Null);
    }

    [Test]
    public void Format_ZeroCopies_IsRejected()
    {
        var request = ValidFormat();
        request.MaxCopies = 0;
        Assert.That(FormatRules.CheckFormat(request), Is.Not.Null);
    }

    [Test]
    public void Format_MarkThatIsNotALetter_IsRejected()
    {
        var request = ValidFormat();
        request.LegalMarks = ["HI"];
        Assert.That(FormatRules.CheckFormat(request), Is.Not.Null);
    }

    [Test]
    public void Format_UsedByRunningTournament_CantChange()
    {
        // UC3 2a
        var running = new List<TournamentDto> { new() { Name = "Friday Cup", FormatId = "standard", Status = "RUNNING" } };

        Assert.That(FormatRules.CheckNotInUse("standard", running), Is.Not.Null);
        Assert.That(FormatRules.CheckNotInUse("expanded", running), Is.Null);
    }
}
