using System;

public sealed class CircuitLayout
{
    private const int Segments = 1024;
    private readonly double[] x = new double[Segments + 1];
    private readonly double[] z = new double[Segments + 1];
    private readonly double[] distances = new double[Segments + 1];

    public double Length => distances[Segments];

    public CircuitLayout(int index)
    {
        if (index < 0 || index > 2)
            throw new ArgumentOutOfRangeException(nameof(index));

        for (int i = 0; i <= Segments; i++)
        {
            double angle = 2.0 * Math.PI * i / Segments;
            double sin = Math.Sin(angle);
            double bend = index == 1 ? 14.0 : index == 2 ? -12.0 : 0.0;
            double vertical = index == 1 ? 6.0 : index == 2 ? -7.0 : 0.0;
            double radius = index == 0 ? 36.0 : 40.0;
            x[i] = 52.0 * Math.Cos(angle) + bend * sin * sin;
            z[i] = radius * sin + vertical * Math.Sin(2.0 * angle);
            if (i > 0)
            {
                double dx = x[i] - x[i - 1];
                double dz = z[i] - z[i - 1];
                distances[i] = distances[i - 1] + Math.Sqrt(dx * dx + dz * dz);
            }
        }
    }

    public void Sample(double progress, out float positionX, out float positionZ,
        out float forwardX, out float forwardZ)
    {
        double wrapped = progress - Math.Floor(progress);
        double target = wrapped * Length;
        int segment = Array.BinarySearch(distances, target);
        if (segment < 0) segment = ~segment - 1;
        segment = Math.Max(0, Math.Min(Segments - 1, segment));
        double length = distances[segment + 1] - distances[segment];
        double fraction = (target - distances[segment]) / length;
        double dx = x[segment + 1] - x[segment];
        double dz = z[segment + 1] - z[segment];
        positionX = (float)(x[segment] + dx * fraction);
        positionZ = (float)(z[segment] + dz * fraction);
        forwardX = (float)(dx / length);
        forwardZ = (float)(dz / length);
    }
}
