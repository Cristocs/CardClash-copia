using TCGLogicServer.Services;

namespace TCGLogicServer.Tests;

// Integration tests: T2 gRPC client -> Java T3 -> Supabase.
// [Explicit] = only run when you start them by hand, because they need the Java data server running on port 5203.
[TestFixture, Explicit("needs the Java data server running on localhost:5203")]
public class DataServerConnectionTests
{
    [Test]
    public async Task GetCardsByIds_ReturnsKnownCards_AndSkipsUnknown()
    {
        using var client = new CardCatalogGrpcClient();

        var cards = await client.GetCardsByIdsAsync(["me5-48", "sve-7", "abc-999"]);

        // abc-999 is not in the DB, so it must simply be missing (T2 turns that into UNKNOWN_CARD)
        Assert.That(cards.Select(c => c.Id), Is.EquivalentTo(new[] { "me5-48", "sve-7" }));
    }

    [Test]
    public async Task GetCardsByIds_BasicEnergy_HasNoRegulationMark()
    {
        using var client = new CardCatalogGrpcClient();

        var cards = await client.GetCardsByIdsAsync(["sve-7"]);

        // DB null -> "" over gRPC -> null again in C#
        Assert.That(cards.Single().RegulationMark, Is.Null);
    }

    [Test]
    public async Task GetFormat_Standard_HasLegalMarks()
    {
        using var client = new CardCatalogGrpcClient();

        var format = await client.GetFormatAsync("Standard");

        Assert.That(format.AllowedRegulationMarks, Is.EquivalentTo(new[] { "H", "I", "J" }));
    }
}
