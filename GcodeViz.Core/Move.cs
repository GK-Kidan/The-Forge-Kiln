namespace GcodeViz.Core;


public readonly struct Move
{
    public Vec3 Start { get; }
    public Vec3 End { get; }
    public double Extrusion { get; }
    public double FeedRate { get; }
    public int SourceLine { get; }
    public int LayerIndex { get; }

    public Move(Vec3 start, Vec3 end, double extrusion, double feedRate, int sourceLine, int layerIndex)
    {
        Start = start;
        End = end;
        Extrusion = extrusion;
        FeedRate = feedRate;
        SourceLine = sourceLine;
        LayerIndex = layerIndex;
    }
    
    public SegmentType Type => (Extrusion, Length) switch
        {
            ( > 0, > 0) => SegmentType.Extrusion,
            ( 0, > 0) => SegmentType.Travel,
            ( < 0, 0) => SegmentType.Retraction,
            ( < 0, > 0) => SegmentType.Wipe,
            ( > 0, 0) => SegmentType.Prime,
            _ => SegmentType.None
        };

    public double MoveTime(double length, double targetSpeed, double acceleration)
    {
    if (targetSpeed <= 0 || length <= 0) return 0;

    double accelDistance = (targetSpeed * targetSpeed) / (2 * acceleration);

    if (2 * accelDistance <= length)
    {
        // trapezoid: accelerate, cruise, decelerate
    }
    else
    {
        // triangle: never reaches targetSpeed
    }
    }

    public override string ToString() => $"L{SourceLine} [{LayerIndex}] {Start} -> {End} E{Extrusion:F4} {Type}";
    public double Length => Start.DistanceTo(End);
}
