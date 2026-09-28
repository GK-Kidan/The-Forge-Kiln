namespace GcodeViz.Core;

public sealed record PrinterProfile
{
    public double FilamentDiameter { get; init; } = 1.75;
    public double FilamentDensity { get; init; } = 1.24;
    public double PrintAcceleration { get; init; } = 5000;
    public double TravelAcceleration { get; init; } = 7000;
    public double ZAcceleration { get; init; } = 500;
    public double ZMaxSpeed { get; init; } = 12;
    public double EMaxSpeed { get; init; } = 25;
    public double EAcceleration { get; init; } = 5000;
    public double JerkXY { get; init; } = 9;
}

public static class TimeEstimator
{
    public static double MoveTime(double length, double targetSpeed, double acceleration, double entrySpeed = 0, double exitSpeed = 0)
    {
        if (targetSpeed <= 0 || length <= 0 || acceleration <= 0) return 0;

        double accelDistance = (targetSpeed * targetSpeed - entrySpeed * entrySpeed) / (2 * acceleration);
        double deccelDistance = (targetSpeed * targetSpeed - exitSpeed * exitSpeed) / (2 * acceleration);

        if (deccelDistance + accelDistance <= length)
            {
                double accelTime = (targetSpeed - entrySpeed)/acceleration;
                double cruiseTime = (length-(accelDistance + deccelDistance)) / targetSpeed;
                double deccelTime = (targetSpeed - exitSpeed)/acceleration;
                return accelTime + cruiseTime + deccelTime;
            }
        else
            {
                double vPeak = Math.Sqrt(( 2 * acceleration * length + (entrySpeed * entrySpeed) + (exitSpeed * exitSpeed))/2);
                return (vPeak - entrySpeed) / acceleration + (vPeak - exitSpeed) / acceleration;
            }
    }
    public static double JunctionSpeed(Vec3 dirIn, Vec3 dirOut, double speedIn, double speedOut, double jerk)
    {
        Vec3 delta = dirOut - dirIn;
        double limitX = jerk / Math.Abs(delta.X);
        double limitY = jerk / Math.Abs(delta.Y);
        return Math.Min(Math.Min(speedIn, speedOut), Math.Min(limitX, limitY));
    }
    public static double EstimateSeconds(Move m, PrinterProfile p)
    {
        double a = AccelerationFor(m, p);

        return m.Type switch 
        {
            SegmentType.Retraction or SegmentType.Prime =>
                MoveTime(Math.Abs(m.Extrusion), Math.Min(m.FeedRate / 60.0, p.EMaxSpeed), a),

            SegmentType.Travel when m.IsZOnly =>
                MoveTime(m.Length, Math.Min(m.FeedRate / 60.0, p.ZMaxSpeed), a),

            _ => MoveTime(m.Length, m.FeedRate / 60.0, a)
        };
    }

    public static double EstimateSeconds(Move m, PrinterProfile p, double entrySpeed, double exitSpeed)
    {
        double a = AccelerationFor(m, p);

        return m.Type switch 
        {
            SegmentType.Retraction or SegmentType.Prime =>
                MoveTime(Math.Abs(m.Extrusion), Math.Min(m.FeedRate / 60.0, p.EMaxSpeed), a),

            SegmentType.Travel when m.IsZOnly =>
                MoveTime(m.Length, Math.Min(m.FeedRate / 60.0, p.ZMaxSpeed), a),

            _ => MoveTime(m.Length, m.FeedRate / 60.0, a, entrySpeed, exitSpeed)
        };
    }

    private static double AccelerationFor(Move m, PrinterProfile p) => m.Type switch
    {
        SegmentType.Retraction or SegmentType.Prime => p.EAcceleration,
        SegmentType.Travel when m.IsZOnly => p.ZAcceleration,
        SegmentType.Travel => p.TravelAcceleration,
        _ => p.PrintAcceleration
    };

    public static double[] PlanSpeeds(IReadOnlyList<Move> moves, PrinterProfile p)
    {
        int n = moves.Count;
        double[] speeds = new double[n + 1];   


        // pass 1: junctions
        for (int i = 0; i < n - 1; i++)
        {
            Move a = moves[i];
            Move b = moves[i + 1];

            speeds[i + 1] = JunctionSpeed(a.Direction, b.Direction, a.FeedRate / 60.0, b.FeedRate / 60.0, p.JerkXY);
        }

        // pass 2: backwards
        for (int i = n - 1; i >= 0; i--)
        {
            Move m = moves[i];
            double a = AccelerationFor(m, p);
            double d = m.Length;

            speeds[i] = Math.Min(speeds[i], Math.Sqrt(speeds[i+1] * speeds[i+1] + 2 * a * d));
        }

        // pass 3: forwards
        for (int i = 0; i < n; i++)
        {
            Move m = moves[i];
            double a = AccelerationFor(m, p);
            double d = m.Length;

            speeds[i + 1] = Math.Min(speeds[i+1], Math.Sqrt(speeds[i] * speeds[i]+ 2 * a * d));
        }

        return speeds;
    }
}
