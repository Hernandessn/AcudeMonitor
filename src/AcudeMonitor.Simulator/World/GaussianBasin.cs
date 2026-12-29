namespace AcudeMonitor.Simulator.World;

/// <summary>A round depression in the bed, deepest at its center.</summary>
public sealed class GaussianBasin
{
    public GaussianBasin(LocalPoint center, double peakDepth, double sigma)
    {
        // Negated comparisons so that NaN is rejected too.
        if (!(peakDepth > 0))
            throw new ArgumentOutOfRangeException(nameof(peakDepth), "A profundidade de pico deve ser maior que zero.");

        if (!(sigma > 0))
            throw new ArgumentOutOfRangeException(nameof(sigma), "O sigma deve ser maior que zero.");

        Center = center;
        PeakDepth = peakDepth;
        Sigma = sigma;
    }

    public LocalPoint Center { get; }

    /// <summary>Depth at the center, in meters.</summary>
    public double PeakDepth { get; }

    /// <summary>Horizontal spread, in meters.</summary>
    public double Sigma { get; }

    public double DepthAt(LocalPoint point)
    {
        var dx = point.X - Center.X;
        var dy = point.Y - Center.Y;

        return PeakDepth * Math.Exp(-(dx * dx + dy * dy) / (2 * Sigma * Sigma));
    }
}
