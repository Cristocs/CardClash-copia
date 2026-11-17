using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

// R-38: casual matchmaking (UC11, UC12)
[TestFixture]
public class MatchmakingRulesTests
{
    private static readonly DateTimeOffset Friday = new(2026, 11, 20, 0, 0, 0, TimeSpan.Zero);

    private static AvailabilitySlotDto Slot(int fromHour, int toHour, string format = "standard") => new()
    {
        FormatId = format,
        StartTime = Friday.AddHours(fromHour),
        EndTime = Friday.AddHours(toHour)
    };

    private static MatchRequestDto Request(string status = MatchmakingRules.Pending) => new()
    {
        Id = 1,
        RequesterId = 4,
        OpponentId = 2,
        FormatId = "standard",
        ProposedTime = Friday.AddHours(19),
        Status = status
    };

    // ── Availability (UC11) ──

    [Test]
    public void Slots_EndBeforeStart_IsRejected()
    {
        Assert.That(MatchmakingRules.CheckSlots([Slot(20, 18)]), Is.Not.Null);
    }

    [Test]
    public void Slots_NoFormat_IsRejected()
    {
        Assert.That(MatchmakingRules.CheckSlots([Slot(18, 20, format: " ")]), Is.Not.Null);
    }

    [Test]
    public void Slots_Empty_IsAllowed()
    {
        // 3c: removing every slot is fine
        Assert.That(MatchmakingRules.CheckSlots([]), Is.Null);
    }

    [Test]
    public void Merge_OverlappingSlots_BecomeOne()
    {
        var merged = MatchmakingRules.MergeSlots([Slot(17, 20), Slot(19, 22)]);

        Assert.That(merged, Has.Count.EqualTo(1));
        Assert.That(merged[0].StartTime, Is.EqualTo(Friday.AddHours(17)));
        Assert.That(merged[0].EndTime, Is.EqualTo(Friday.AddHours(22)));
    }

    [Test]
    public void Merge_SlotInsideAnother_KeepsTheBigOne()
    {
        var merged = MatchmakingRules.MergeSlots([Slot(17, 22), Slot(18, 19)]);

        Assert.That(merged, Has.Count.EqualTo(1));
        Assert.That(merged[0].EndTime, Is.EqualTo(Friday.AddHours(22)));
    }

    [Test]
    public void Merge_SeparateSlots_StayApart()
    {
        Assert.That(MatchmakingRules.MergeSlots([Slot(10, 12), Slot(18, 20)]), Has.Count.EqualTo(2));
    }

    [Test]
    public void Merge_DifferentFormats_AreNotMerged()
    {
        Assert.That(MatchmakingRules.MergeSlots([Slot(17, 20), Slot(18, 21, format: "expanded")]), Has.Count.EqualTo(2));
    }

    // ── Match requests (UC12) ──

    [Test]
    public void Send_ToYourself_IsRejected()
    {
        var request = new SendMatchRequestDto { RequesterId = 2, OpponentId = 2, ProposedTime = Friday.AddDays(1) };
        Assert.That(MatchmakingRules.CheckSend(request, Friday), Is.Not.Null);
    }

    [Test]
    public void Send_InThePast_IsRejected()
    {
        var request = new SendMatchRequestDto { RequesterId = 4, OpponentId = 2, ProposedTime = Friday.AddHours(-1) };
        Assert.That(MatchmakingRules.CheckSend(request, Friday), Is.Not.Null);
    }

    [Test]
    public void Send_OpponentFreeAtThatTime_IsAllowed()
    {
        var request = new SendMatchRequestDto { RequesterId = 4, OpponentId = 2, ProposedTime = Friday.AddHours(19) };
        Assert.That(MatchmakingRules.CheckOpponentAvailable([Slot(17, 21)], request), Is.Null);
    }

    [Test]
    public void Send_OpponentNotFree_IsRejected()
    {
        var request = new SendMatchRequestDto { RequesterId = 4, OpponentId = 2, ProposedTime = Friday.AddHours(22) };
        Assert.That(MatchmakingRules.CheckOpponentAvailable([Slot(17, 21)], request), Is.Not.Null);
    }

    [Test]
    public void Answer_OnlyTheOpponent()
    {
        Assert.That(MatchmakingRules.CheckIsOpponent(Request(), 2), Is.Null);
        Assert.That(MatchmakingRules.CheckIsOpponent(Request(), 4), Is.Not.Null);
    }

    [Test]
    public void Cancel_OnlyTheRequester()
    {
        Assert.That(MatchmakingRules.CheckIsRequester(Request(), 4), Is.Null);
        Assert.That(MatchmakingRules.CheckIsRequester(Request(), 2), Is.Not.Null);
    }

    [Test]
    public void Answer_AlreadyAnswered_IsRejected()
    {
        Assert.That(MatchmakingRules.CheckIsPending(Request(MatchmakingRules.Declined)), Is.Not.Null);
    }

    [Test]
    public void Expired_PendingAfterItsTime()
    {
        // 4b: nobody answered before the time slot started
        Assert.That(MatchmakingRules.IsExpired(Request(), Friday.AddHours(20)), Is.True);
        Assert.That(MatchmakingRules.IsExpired(Request(), Friday.AddHours(18)), Is.False);
        Assert.That(MatchmakingRules.IsExpired(Request(MatchmakingRules.Accepted), Friday.AddHours(20)), Is.False);
    }
}
