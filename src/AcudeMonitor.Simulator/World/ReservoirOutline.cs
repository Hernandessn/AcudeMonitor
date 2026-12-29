namespace AcudeMonitor.Simulator.World;

public class ReservoirOutline
{
    public double MinX { get; }
    public double MinY { get; }
    public double MaxX { get; }
    public double MaxY { get; }
    private const double Tolerance = 1e-6;

    public IReadOnlyList<LocalPoint> Points { get; }

    public ReservoirOutline(IReadOnlyList<LocalPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        if (points.Count < 3)
            throw new ArgumentException(
                "O contorno do reservatório deve possuir pelo menos três pontos.",
                nameof(points));

        Points = Array.AsReadOnly(points.ToArray());
        MinX = Points.Min(p => p.X);
        MinY = Points.Min(p => p.Y);
        MaxX = Points.Max(p => p.X);
        MaxY = Points.Max(p => p.Y);
    }

    /// <summary>Shortest distance to any edge, in meters. Always positive, inside or outside.</summary>
    public double DistanceToBoundary(LocalPoint point)
    {
        var shortest = double.PositiveInfinity;

        for (int i = 0, j = Points.Count - 1; i < Points.Count; j = i++)
        {
            shortest = Math.Min(shortest, DistanceToSegment(point, Points[j], Points[i]));
        }

        return shortest;
    }

    public bool Contains(LocalPoint point)
    {
        int count = Points.Count;
        bool inside = false;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            var a = Points[j];
            var b = Points[i];

            // Points on the boundary are considered inside the reservoir.
            if (IsOnSegment(point, a, b)) return true;

            bool intersects = (a.Y > point.Y) != (b.Y > point.Y);

            if (intersects)
            {
                double intersectionX =
                    a.X + (point.Y - a.Y) *
                    (b.X - a.X) / (b.Y - a.Y);

                if (point.X < intersectionX)
                    inside = !inside;
            }
        }

        return inside;
    }

    private static bool IsOnSegment(LocalPoint point, LocalPoint a, LocalPoint b) =>
        DistanceToSegment(point, a, b) <= Tolerance;

    private static double DistanceToSegment(LocalPoint point, LocalPoint a, LocalPoint b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lengthSquared = dx * dx + dy * dy;

        // Position of the closest point along the segment: 0 is "a", 1 is "b".
        var t = lengthSquared == 0
            ? 0
            : Math.Clamp(((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared, 0, 1);

        var distanceX = point.X - (a.X + t * dx);
        var distanceY = point.Y - (a.Y + t * dy);

        return Math.Sqrt(distanceX * distanceX + distanceY * distanceY);
    }
}
