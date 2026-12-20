using ReplayServer.Domain;

namespace Replays.Tests;

/// <summary>The numbering rules of the server's <see cref="Replay"/>.</summary>
public sealed class ReplayTests
{
    private static ReplayCommand Command(int seq, string payload = "{\"kind\":\"StepCommand\"}") =>
        new(seq, "StepCommand", payload, Replay.Sha256(payload));

    private static Replay WithTwo()
    {
        var replay = Replay.Create("r1", new ReplayMetadata(42, "Normal", "g1")).Value!;
        Assert.True(replay.Append(1, [Command(1), Command(2)]).Ok);
        return replay;
    }

    [Fact]
    public void A_repeated_batch_adds_nothing()
    {
        var replay = WithTwo();
        var result = replay.Append(1, [Command(1), Command(2)]);
        Assert.Equal((true, true, 2), (result.Ok, result.IsDuplicate, result.LastSeq));
        Assert.Equal(2, replay.Commands.Count);
    }

    [Fact]
    public void A_gap_is_refused_with_the_expected_number()
    {
        var error = WithTwo().Append(4, [Command(4), Command(5)]).Error!;
        Assert.Equal((ReplayErrorCode.Conflict, ConflictType.Gap, 3), (error.Code, error.Conflict!.Value, error.ExpectedFromSeq!.Value));
    }

    [Fact]
    public void An_overlap_with_the_same_commands_adds_only_the_new_ones()
    {
        var replay = WithTwo();
        var result = replay.Append(2, [Command(2), Command(3), Command(4)]);
        Assert.Equal((true, false, 4), (result.Ok, result.IsDuplicate, result.LastSeq));
    }

    [Fact]
    public void Another_command_under_a_stored_number_is_a_mismatch()
    {
        var replay = WithTwo();
        var error = replay.Append(2, [Command(2, "{\"kind\":\"WaitCommand\"}")]).Error!;
        Assert.Equal((ReplayErrorCode.Conflict, ConflictType.Mismatch, 2), (error.Code, error.Conflict!.Value, error.ConflictSeq!.Value));
        Assert.Equal(2, replay.LastSeq);
    }

    [Theory]
    [InlineData(0)] // numbers start at 1
    [InlineData(-1)]
    public void A_batch_from_below_one_is_invalid(int fromSeq) =>
        Assert.Equal(ReplayErrorCode.InvalidBatch, WithTwo().Append(fromSeq, [Command(fromSeq)]).Error!.Code);

    [Fact]
    public void A_wrong_hash_wrong_numbers_or_no_commands_are_invalid()
    {
        var replay = WithTwo();
        Assert.Equal(ReplayErrorCode.InvalidBatch, replay.Append(3, [Command(3) with { Hash = "abc" }]).Error!.Code);
        Assert.Equal(ReplayErrorCode.InvalidBatch, replay.Append(3, [Command(4)]).Error!.Code);
        Assert.Equal(ReplayErrorCode.InvalidBatch, replay.Append(3, []).Error!.Code);
        Assert.Equal(2, replay.LastSeq);
    }

    [Fact]
    public void Complete_needs_the_last_number_and_can_be_repeated_but_not_changed()
    {
        var replay = WithTwo();
        Assert.Equal(ConflictType.Gap, replay.Complete(new ReplayCompletion(3, "{}", "h")).Error!.Conflict);
        Assert.Equal(ConflictType.Mismatch, replay.Complete(new ReplayCompletion(1, "{}", "h")).Error!.Conflict);
        Assert.True(replay.Complete(new ReplayCompletion(2, "{\"a\":1}", "h")).Ok);
        Assert.True(replay.Complete(new ReplayCompletion(2, "{ \"a\": 1 }", "H")).Ok);
        Assert.Equal(ConflictType.Mismatch, replay.Complete(new ReplayCompletion(2, "{\"a\":2}", "h2")).Error!.Conflict);
    }

    [Fact]
    public void Nothing_is_appended_after_complete()
    {
        var replay = WithTwo();
        replay.Complete(new ReplayCompletion(2, "{}", "h"));
        Assert.Equal(ReplayErrorCode.Conflict, replay.Append(3, [Command(3)]).Error!.Code);
        Assert.Equal(2, replay.LastSeq);
    }
}
