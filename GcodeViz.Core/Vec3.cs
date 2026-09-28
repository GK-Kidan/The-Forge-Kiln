using System.Numerics;

namespace GcodeViz.Core;

public readonly struct Vec3
{
    public double X { get; }
    public double Y { get; }
    public double Z { get; }

    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator /(Vec3 v, double s) => new(v.X / s, v.Y / s, v.Z / s);


    public Vec3(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }
    public override string ToString() => $"({X:F3}, {Y:F3}, {Z:F3})";
    public double DistanceTo(Vec3 other)
    {
        double dx = other.X - X;
        double dy = other.Y - Y;
        double dz = other.Z - Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
