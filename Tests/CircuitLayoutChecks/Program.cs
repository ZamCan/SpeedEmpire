using System;

internal static class Program
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static (float X, float Z, float ForwardX, float ForwardZ) Sample(CircuitLayout layout, double progress)
    {
        layout.Sample(progress, out float x, out float z, out float fx, out float fz);
        return (x, z, fx, fz);
    }

    private static double Distance(float ax, float az, float bx, float bz)
    {
        double x = ax - bx;
        double z = az - bz;
        return Math.Sqrt(x * x + z * z);
    }

    private static void Main()
    {
        var layouts = new[] { new CircuitLayout(0), new CircuitLayout(1), new CircuitLayout(2) };
        foreach (CircuitLayout layout in layouts)
        {
            Check(layout.Length > 250 && layout.Length < 400, "Circuit length is outside the expected range.");
            var start = Sample(layout, 0);
            var wrap = Sample(layout, 1);
            var negative = Sample(layout, -0.25);
            var positive = Sample(layout, 0.75);
            Check(Distance(start.X, start.Z, wrap.X, wrap.Z) < 0.001, "Circuit must close at the finish.");
            Check(Distance(negative.X, negative.Z, positive.X, positive.Z) < 0.001, "Progress must wrap in both directions.");

            const int steps = 512;
            double expected = layout.Length / steps;
            var previous = start;
            for (int i = 1; i <= steps; i++)
            {
                var current = Sample(layout, (double)i / steps);
                double distance = Distance(previous.X, previous.Z, current.X, current.Z);
                Check(Math.Abs(distance - expected) < expected * 0.02,
                    "Equal progress must represent approximately equal road distance.");
                double tangentLength = Math.Sqrt(current.ForwardX * current.ForwardX + current.ForwardZ * current.ForwardZ);
                Check(Math.Abs(tangentLength - 1) < 0.001, "Traffic heading must be normalized.");
                double dot = previous.ForwardX * current.ForwardX + previous.ForwardZ * current.ForwardZ;
                double angle = Math.Acos(Math.Max(-1, Math.Min(1, dot)));
                if (angle > 0.0001)
                    Check(distance / angle > 7.5, "A bend is too tight for the 12-meter-wide road.");
                previous = current;
            }

            for (int i = 0; i < 256; i++)
            {
                var a = Sample(layout, (double)i / 256);
                var b = Sample(layout, (double)(i + 1) / 256);
                double leftX = a.X - a.ForwardZ * 6;
                double leftZ = a.Z + a.ForwardX * 6;
                double nextLeftX = b.X - b.ForwardZ * 6;
                double nextLeftZ = b.Z + b.ForwardX * 6;
                double rightX = a.X + a.ForwardZ * 6;
                double rightZ = a.Z - a.ForwardX * 6;
                double winding = (nextLeftZ - leftZ) * (rightX - leftX)
                    - (nextLeftX - leftX) * (rightZ - leftZ);
                Check(winding > 0, "Road triangles must face upwards and not fold at bends.");
            }
        }

        var harbor = Sample(layouts[0], 0.25);
        var desert = Sample(layouts[1], 0.25);
        var valley = Sample(layouts[2], 0.25);
        Check(Distance(harbor.X, harbor.Z, desert.X, desert.Z) > 5, "Desert layout must differ from harbor.");
        Check(Distance(harbor.X, harbor.Z, valley.X, valley.Z) > 5, "Valley layout must differ from harbor.");
        Check(Distance(desert.X, desert.Z, valley.X, valley.Z) > 10, "Desert and valley layouts must differ.");
        Console.WriteLine("Circuit closure, wrapping, distance sampling, headings and layout differences passed.");
    }
}
