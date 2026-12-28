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

    private static bool IsOnSegment(
        LocalPoint point,
        LocalPoint a,
        LocalPoint b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;

        double lengthSquared = dx * dx + dy * dy;

        if (lengthSquared == 0)
        {
            double distanceSquared =
                Math.Pow(point.X - a.X, 2) +
                Math.Pow(point.Y - a.Y, 2);

            return distanceSquared <= Tolerance * Tolerance;
        }

        double t = (
            (point.X - a.X) * dx +
            (point.Y - a.Y) * dy
        ) / lengthSquared;

        t = Math.Clamp(t, 0, 1);

        double closestX = a.X + t * dx;
        double closestY = a.Y + t * dy;

        double distanceX = point.X - closestX;
        double distanceY = point.Y - closestY;

        return distanceX * distanceX +
               distanceY * distanceY <= Tolerance * Tolerance;
    }
}