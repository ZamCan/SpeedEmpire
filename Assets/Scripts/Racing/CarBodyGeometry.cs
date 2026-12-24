using System;

public static class CarBodyGeometry
{
    public struct Point
    {
        public float X;
        public float Y;
        public float Z;

        public Point(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    public static void Build(out Point[] vertices, out int[] triangles)
    {
        float[] z = { -2.15f, -1.65f, -0.75f, 0.65f, 1.55f, 2.15f };
        float[] widths = { 0.78f, 0.97f, 1.0f, 0.97f, 0.90f, 0.75f };
        float[] tops = { 0.26f, 0.40f, 0.37f, 0.39f, 0.29f, 0.15f };
        vertices = new Point[z.Length * 4];
        for (int i = 0; i < z.Length; i++)
        {
            float w = widths[i];
            vertices[i * 4] = new Point(-w * 0.9f, -0.23f, z[i]);
            vertices[i * 4 + 1] = new Point(w * 0.9f, -0.23f, z[i]);
            vertices[i * 4 + 2] = new Point(w, tops[i], z[i]);
            vertices[i * 4 + 3] = new Point(-w, tops[i], z[i]);
        }

        triangles = new int[(z.Length - 1) * 4 * 6 + 12];
        int next = 0;
        for (int i = 0; i < z.Length - 1; i++)
        {
            for (int side = 0; side < 4; side++)
            {
                int a = i * 4 + side;
                int b = i * 4 + (side + 1) % 4;
                int c = b + 4;
                int d = a + 4;
                triangles[next++] = a; triangles[next++] = b; triangles[next++] = c;
                triangles[next++] = a; triangles[next++] = c; triangles[next++] = d;
            }
        }
        triangles[next++] = 0; triangles[next++] = 2; triangles[next++] = 1;
        triangles[next++] = 0; triangles[next++] = 3; triangles[next++] = 2;
        int end = vertices.Length - 4;
        triangles[next++] = end; triangles[next++] = end + 1; triangles[next++] = end + 2;
        triangles[next++] = end; triangles[next++] = end + 2; triangles[next++] = end + 3;
    }
}
