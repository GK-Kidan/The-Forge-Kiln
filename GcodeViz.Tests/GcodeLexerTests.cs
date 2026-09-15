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
}