namespace AcudeMonitor.Simulator.World;

/// <summary>Sum of basins, faded to zero towards the shore.</summary>
public sealed class DepthModel
{
    private readonly GaussianBasin[] _basins;
    private readonly double _marginWidth;

    public DepthModel(ReservoirOutline outline, IReadOnlyList<GaussianBasin> basins, double marginWidth)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(basins);

        if (!(marginWidth > 0))
            throw new ArgumentOutOfRangeException(nameof(marginWidth), "A largura da margem deve ser maior que zero.");

        Outline = outline;
        _basins = basins.ToArray();
        _marginWidth = marginWidth;
    }

    public ReservoirOutline Outline { get; }

    /// <summary>Depth in meters, positive downwards. Zero outside the outline.</summary>
    public double DepthAt(LocalPoint point)
    {
        if (!Outline.Contains(point))
            return 0;

        var shoreFactor = Math.Min(Outline.DistanceToBoundary(point) / _marginWidth, 1);

        return _basins.Sum(basin => basin.DepthAt(point)) * shoreFactor;
    }
}
