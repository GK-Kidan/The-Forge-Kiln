using System;

namespace GcodeViz.Core;

public static class GcodeAnalyser
{
    public static GcodeAnalysis Analyse(IReadOnlyList<Move> moves, PrinterProfile p)
    {
        var run = new List<Move>();
        var CummulativeTime = new List<double>();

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
                PlanAndTime(run, p, CummulativeTime , ref totalSeconds);
                run.Clear();

                totalSeconds += TimeEstimator.EstimateSeconds(m, p);
                CummulativeTime.Add(totalSeconds);
            }
        }

        PlanAndTime(run, p, CummulativeTime, ref totalSeconds);

        int layerCount = moves.Select(m => m.LayerIndex).DefaultIfEmpty(-1).Max() + 1;
        double netExtrusion = moves.Sum(m => m.Extrusion);

        double radius = p.FilamentDiameter / 2;
        double volume = netExtrusion * radius * radius * Math.PI;
        double grams = volume/1000 * p.FilamentDensity;

        return new GcodeAnalysis
        {
            CumulativeMoveTimes = CummulativeTime   ,
            MoveCount = moves.Count,
            LayerCount = layerCount,
            FilamentMetres = netExtrusion/1000,
            FilamentGrams = grams,
            EstimatedSeconds = totalSeconds
        };
    }

    public sealed record GcodeAnalysis
    {
        public required IReadOnlyList<double> CumulativeMoveTimes { get; init; }
        public int MoveCount { get; init; }
        public int LayerCount { get; init; }
        public double FilamentMetres { get; init; }
        public double FilamentGrams { get; init; }
        public double EstimatedSeconds { get; init; }
    }
    
    private static void PlanAndTime(IReadOnlyList<Move> run, PrinterProfile p, List<double> Cumulative, ref double total)
    {
        if (run.Count == 0) return;

        double[] speeds = TimeEstimator.PlanSpeeds(run, p);

        for (int i = 0; i < run.Count; i++)
        {
            total += TimeEstimator.EstimateSeconds(run[i], p, speeds[i], speeds[i + 1]);
            Cumulative.Add(total);
        }
    }
}
