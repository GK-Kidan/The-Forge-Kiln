namespace GcodeViz.Core;

public sealed class MachineState
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double E { get; set; }
    public double FeedRate { get; set; }
    public int LayerIndex { get; set; } = -1;

    public PositioningMode XyzMode { get; set; } = PositioningMode.Absolute;
    public PositioningMode ExtruderMode { get; set; } = PositioningMode.Absolute;
    public MotionMode Motion { get; set; } = MotionMode.Linear;
    
}