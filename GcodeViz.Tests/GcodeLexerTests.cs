using GcodeViz.Core;
using Xunit;

namespace GcodeViz.Tests;

public class GcodeLexerTests
{
    [Fact]
    public void ParsesSimpleLine()
    {
        var words = GcodeLexer.Tokenise("G1 X10.5").ToList();

        Assert.Equal(2, words.Count);
        Assert.Equal(new GcodeWord('G', 1), words[0]);
        Assert.Equal(new GcodeWord('X', 10.5), words[1]);
    }
    [Fact]
    public void G92DoesNotEmitAMove()
    {
        var moves = GcodeParser.Parse(new[] { "G92 E0" }).ToList();
        Assert.Empty(moves);
    }

    [Fact]
    public void RelativePositioningAccumulates()
    {
        var moves = GcodeParser.Parse(new[]
        {
            "G91",
            "G1 X10",
            "G1 X10"
        }).ToList();

        Assert.Equal(20, moves[1].End.X);
    }
    [Fact]
    public void AbsoluteExtrusionComputesDelta()
    {
        var moves = GcodeParser.Parse(new[]
        {
            "M82",
            "G1 X10 E0.5",
            "G1 X20 E0.5"
        }).ToList();

        Assert.Equal(0.5, moves[0].Extrusion);
        Assert.Equal(0.0, moves[1].Extrusion);
    }
    [Fact]
    public void FeedRatePersists()
    {
        var moves = GcodeParser.Parse(new[]
        {
            "G1 X10 F1800",
            "G1 X20"
        }).ToList();

        Assert.Equal(1800, moves[1].FeedRate);
    }
    [Fact]
    public void LongMoveUsesTrapezoid()
    {
        double t = TimeEstimator.MoveTime(10, 50, 5000);
        Assert.Equal(0.21, t, 4);
    }

    [Fact]
    public void ShortMoveUsesTriangle()
    {
        double t = TimeEstimator.MoveTime(0.3, 50, 5000);
        Assert.Equal(0.0155, t, 4);
    }


    [Fact]
    public void ZeroLengthReturnsZero()
    {
        Assert.Equal(0, TimeEstimator.MoveTime(0, 50, 5000));
    }

    [Fact]
    public void DirectionIsUnitVector()
    {
        var m = new Move(new Vec3(0, 0, 0), new Vec3(3, 4, 0), 0, 0, 0, 0);

        Assert.Equal(0.6, m.Direction.X, 6);
        Assert.Equal(0.8, m.Direction.Y, 6);
    }

    [Fact]
    public void RightAngleIsLimitedByJerk()
    {
        double v = TimeEstimator.JunctionSpeed(new Vec3(1, 0, 0), new Vec3(0, 1, 0), 50, 50, 9);
        Assert.Equal(9, v, 6);
    }
    [Fact]
    public void EntryAndExitSpeedsShortenLongMove()
    {
        double t = TimeEstimator.MoveTime(10, 50, 5000, entrySpeed: 30, exitSpeed: 30);
        Assert.Equal(0.2016, t, 4);
    }

    [Fact]
    public void EntryAndExitSpeedsShortenShortMove()
    {
        double t = TimeEstimator.MoveTime(0.3, 50, 5000, entrySpeed: 20, exitSpeed: 20);
        Assert.Equal(0.00944, t, 5);
    }

    [Fact]
    public void StraightJunctionKeepsFullSpeed()
    {
        double v = TimeEstimator.JunctionSpeed(new Vec3(1, 0, 0), new Vec3(1, 0, 0), 50, 50, 9);
        Assert.Equal(50, v, 6);
    }

    [Fact]
    public void ReversalIsLimitedByJerk()
    {
        double v = TimeEstimator.JunctionSpeed(new Vec3(1, 0, 0), new Vec3(-1, 0, 0), 50, 50, 9);
        Assert.Equal(4.5, v, 6);
    }

    [Fact]
    public void JunctionCannotExceedSlowerMove()
    {
        double v = TimeEstimator.JunctionSpeed(new Vec3(1, 0, 0), new Vec3(1, 0, 0), 50, 30, 9);
        Assert.Equal(30, v, 6);
    }

    [Fact]
    public void DoubleSpaceDoesNotCrash()
    {
        var words = GcodeLexer.Tokenise("G1  X10").ToList();
        Assert.Equal(2, words.Count);
    }

    [Fact]
    public void ZOnlyMoveRespectsSpeedCap()
    {
        var m = new Move(new Vec3(0, 0, 0), new Vec3(0, 0, 2), 0, 21000, 0, 0);
        double t = TimeEstimator.EstimateSeconds(m, new PrinterProfile());
        Assert.Equal(0.1907, t, 4);
    }

    [Fact]
    public void StraightRunCarriesSpeedThroughJunctions()
    {
        var moves = new[]
        {
            new Move(new Vec3(0,0,0), new Vec3(1,0,0), 0.1, 6000, 0, 0),
            new Move(new Vec3(1,0,0), new Vec3(2,0,0), 0.1, 6000, 0, 0),
            new Move(new Vec3(2,0,0), new Vec3(3,0,0), 0.1, 6000, 0, 0),
        };

        double[] speeds = TimeEstimator.PlanSpeeds(moves, new PrinterProfile());

        Assert.Equal(new double[] { 0, 100, 100, 0 }, speeds.Select(s => Math.Round(s, 3)));
    }
    
    [Fact]
    public void CumulativeTimesMatchMoveCount()
    {
        var moves = GcodeParser.Parse(new[] { "G1 X10 E0.1", "G92 E0", "G1 X20 E0.1" }).ToList();
        var a = GcodeAnalyser.Analyse(moves, new PrinterProfile());

        Assert.Equal(moves.Count, a.CumulativeMoveTimes.Count);
    }
    
    [Fact]
    public void EmptyFileDoesNotThrow()
    {
        var moves = GcodeParser.Parse(Array.Empty<string>()).ToList();
        var a = GcodeAnalyser.Analyse(moves, new PrinterProfile());

        Assert.Equal(0, a.MoveCount);
    }

    [Fact]
    public void FileWithNoLayerMarkersStillParses()
    {
        var moves = GcodeParser.Parse(new[]
        {
            "G1 X10 E0.1",
            "G1 X20 E0.1"
        }).ToList();

        var a = GcodeAnalyser.Analyse(moves, new PrinterProfile());
        Assert.Equal(2, a.MoveCount);
    }
}
