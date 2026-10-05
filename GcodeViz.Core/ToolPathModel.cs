using System;

namespace GcodeViz.Core;

public sealed class ToolpathModel
{
    public required IReadOnlyList<IReadOnlyList<Move>> Layers { get; init; }
    public double MinX {  get; init; }
    public double MaxX {  get; init; }
    public double MinY {  get; init; }
    public double MaxY {  get; init; }
    public double MinZ {  get; init; }
    public double MaxZ {  get; init; }

    public static ToolpathModel Build(IReadOnlyList<Move> moves)
    {
        if (moves.Count == 0)
        return new ToolpathModel { Layers = [], MinX = 0, MaxX = 0, MinY = 0, MaxY = 0, MinZ = 0, MaxZ = 0};
        
        int LayerCount = moves.Max(m => m.LayerIndex) + 1;

        var layers = new List<Move>[LayerCount];
        for (int i = 0; i < LayerCount; i++)
            layers[i] = new List<Move>();

        foreach (Move m in moves)
        {
            if (m.LayerIndex < 0) continue;
            layers[m.LayerIndex].Add(m);
        }

        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;
        double minZ = double.MaxValue, maxZ = double.MinValue;

        foreach (Move m in moves)
        {
            if (m.LayerIndex < 0) continue;
            if (m.Type != SegmentType.Extrusion) continue;
            
            minX = Math.Min(minX, Math.Min(m.Start.X, m.End.X));
            maxX = Math.Max(maxX, Math.Max(m.Start.X, m.End.X));
            minY = Math.Min(minY, Math.Min(m.Start.Y, m.End.Y));
            maxY = Math.Max(maxY, Math.Max(m.Start.Y, m.End.Y));
            minZ = Math.Min(minZ, Math.Min(m.Start.Z, m.End.Z));
            maxZ = Math.Max(maxZ, Math.Max(m.Start.Z, m.End.Z));
}

        return new ToolpathModel
        {
            Layers = layers,
            MinX = minX,
            MaxX = maxX,
            MinY = minY,
            MaxY = maxY,
            MinZ = minZ,
            MaxZ = maxZ
        };
    }
}
