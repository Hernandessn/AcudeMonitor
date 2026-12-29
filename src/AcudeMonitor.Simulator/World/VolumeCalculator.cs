namespace AcudeMonitor.Simulator.World;

/// <summary>Numerical integration of a depth function with the midpoint rule.</summary>
public static class VolumeCalculator
{
    public static double Calculate(
        Func<LocalPoint, double> depth,
        double minX,
        double minY,
        double maxX,
        double maxY,
        double cellSize)
    {
        ArgumentNullException.ThrowIfNull(depth);

        if (!(cellSize > 0))
            throw new ArgumentOutOfRangeException(nameof(cellSize), "O tamanho da célula deve ser maior que zero.");

        if (!(maxX > minX && maxY > minY))
            throw new ArgumentException("Os limites da área são inválidos.");

        var columns = (int)Math.Ceiling((maxX - minX) / cellSize);
        var rows = (int)Math.Ceiling((maxY - minY) / cellSize);

        // Cells are resized so that they cover the rectangle exactly.
        var width = (maxX - minX) / columns;
        var height = (maxY - minY) / rows;

        var sum = 0.0;

        // Integer indexes avoid the drift of accumulating "x += width".
        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                var center = new LocalPoint(minX + (column + 0.5) * width, minY + (row + 0.5) * height);
                sum += depth(center);
            }
        }

        return sum * width * height;
    }
}
