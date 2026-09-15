namespace GcodeViz.Core;

public enum PositioningMode
{
    Absolute,
    Relative
}

public enum MotionMode
{
    Rapid,
    Linear
}

public enum SegmentType
{
    Extrusion,
    Travel,
    Retraction,
    Wipe,
    Prime,
    None
}
