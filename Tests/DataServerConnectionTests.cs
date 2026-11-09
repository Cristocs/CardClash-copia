using Grpc.Net.Client;
using TCG.Grpc;
using TCGLogicServer.Services;

namespace TCGLogicServer.Tests;


[TestFixture, Explicit("needs the Java data server running on localhost:5203")]
public class DataServerConnectionTests
{
    private GrpcChannel _channel = null!;

    // one connection to T3 for all tests in this class
    [OneTimeSetUp]
    public void OpenChannel() => _channel = GrpcChannel.ForAddress("http://localhost:5203");

    [OneTimeTearDown]
    public void CloseChannel() => _channel.Dispose();

 
    private CardCatalogGrpcClient CreateClient() =>
        new(new CardService.CardServiceClient(_channel));

    [Test]
    public async Task GetCardsByIds_ReturnsKnownCards_AndSkipsUnknown()
    {
        var client = CreateClient();

        var cards = await client.GetCardsByIdsAsync(["me5-48", "sve-7", "abc-999"]);
        Print(cards);

        //turns that into UNKNOWN_CARD
        Assert.That(cards.Select(c => c.Id), Is.EquivalentTo(new[] { "me5-48", "sve-7" }));
    }

    [Test]
    public async Task GetCardsByIds_BasicEnergy_HasNoRegulationMark()
    {
        var client = CreateClient();

        var cards = await client.GetCardsByIdsAsync(["sve-7"]);
        Print(cards);

       
        Assert.That(cards.Single().RegulationMark, Is.Null);
    }

    [Test]
    public async Task GetFormat_Standard_HasLegalMarks()
    {
        var client = CreateClient();

        var format = await client.GetFormatAsync("Standard");
        TestContext.Out.WriteLine($"Format: {format.Name}  legal marks: {string.Join(", ", format.AllowedRegulationMarks)}");

        Assert.That(format.AllowedRegulationMarks, Is.EquivalentTo(new[] { "H", "I", "J" }));
    }

    // prints what T3 returned
    private static void Print(IEnumerable<TCG.Shared.Model.Card> cards)
    {
        foreach (var c in cards)
            TestContext.Out.WriteLine(
                $"{c.Id,-12} {c.Name,-25} {c.Supertype,-8} [{string.Join(", ", c.Subtypes)}]  mark: {c.RegulationMark ?? "(none)"}");
    }
}