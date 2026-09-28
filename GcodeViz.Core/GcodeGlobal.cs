
using System;

namespace GcodeViz.Core;

public static class GcodeAnalyser
{

    public static GcodeAnalysis Analyse(IReadOnlyList<Move> moves, PrinterProfile p)
    {
        var run = new List<Move>();

        double totalSeconds = 0;

        foreach (Move m in moves)
        {
            bool participates = m.Length > 0 && !m.IsZOnly;

            if (participates)
            {
                run.Add(m);
            }
            else
            {
                totalSeconds += PlanAndTime(run, p);
                run.Clear();
                totalSeconds += TimeEstimator.EstimateSeconds(m, p);
            }
        }

        totalSeconds += PlanAndTime(run, p);

        int layerCount = moves.Max(m => m.LayerIndex) + 1;
        double netExtrusion = moves.Sum(m => m.Extrusion);

        double radius = p.FilamentDiameter / 2;
        double volume = netExtrusion * radius * radius * Math.PI;
        double grams = volume/1000 * p.FilamentDensity;

        return new GcodeAnalysis
        {
            MoveCount = moves.Count,
            LayerCount = layerCount,
            FilamentMetres = netExtrusion/1000,
            FilamentGrams = grams,
            EstimatedSeconds = totalSeconds
        };
    }
    public sealed record GcodeAnalysis
    {
        public int MoveCount { get; init; }
        public int LayerCount { get; init; }
        public double FilamentMetres { get; init; }
        public double FilamentGrams { get; init; }
        public double EstimatedSeconds { get; init; }
    }
    
    static double PlanAndTime(IReadOnlyList<Move> run, PrinterProfile p)
    {
        if (run.Count == 0) return 0;

        double[] speeds = TimeEstimator.PlanSpeeds(run, p);

        double t = 0;
        for (int i = 0; i < run.Count; i++)
            t += TimeEstimator.EstimateSeconds(run[i], p, speeds[i], speeds[i + 1]);

        return t;
    }
}
