using System;
using System.Collections.Generic;

namespace GreenFlag.View
{
    /// <summary>A point in metres (x right, y up, z forward), as the engine's Vector3.</summary>
    public readonly struct P3
    {
        public readonly float X, Y, Z;
        public P3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public P3(double x, double y, double z) { X = (float)x; Y = (float)y; Z = (float)z; }
        public static P3 operator +(P3 a, P3 b) => new P3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static P3 operator *(P3 a, float k) => new P3(a.X * k, a.Y * k, a.Z * k);
        public static P3 Cross(P3 a, P3 b) => new P3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(P3 a, P3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public P3 Normalized { get { float l = Length; return l < 1e-9f ? new P3(0f, 1f, 0f) : this * (1 / l); } }
    }

    /// <summary>
    /// A mesh in metres with normals, texture coordinates and a colour per vertex, built by the art code and handed to the
    /// engine as is (the engine multiplies the colour by its texture). Kit.S metres = one track unit.
    /// </summary>
    public sealed class ArtMesh
    {
        /// <summary>Metres per track unit (Kit.S in the engine).</summary>
        public const float S = 60f;

        public readonly List<P3> V = new List<P3>(), N = new List<P3>();
        public readonly List<(float u, float v)> UV = new List<(float, float)>();
        public readonly List<Rgb> C = new List<Rgb>();
        public readonly List<int> T = new List<int>();

        public int Count => V.Count;

        public int Add(P3 p, P3 n, float u, float v, Rgb c) { V.Add(p); N.Add(n); UV.Add((u, v)); C.Add(c); return V.Count - 1; }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>A flat quad a-b-c-d (in order round the edge) with its own normal and the given UVs.</summary>
        public void Quad(P3 a, P3 b, P3 c, P3 d, (float u, float v) ua, (float u, float v) ub, (float u, float v) uc, (float u, float v) ud, Rgb col)
        {
            var n = P3.Cross(b - a, d - a).Normalized;
            if (n.Length < 0.5f) n = P3.Cross(c - b, a - b).Normalized;
            int i = Add(a, n, ua.u, ua.v, col); Add(b, n, ub.u, ub.v, col); Add(c, n, uc.u, uc.v, col); Add(d, n, ud.u, ud.v, col);
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        public void Append(ArtMesh m)
        {
            int b = V.Count;
            V.AddRange(m.V); N.AddRange(m.N); UV.AddRange(m.UV); C.AddRange(m.C);
            foreach (int t in m.T) T.Add(b + t);
        }

        /// <summary>A box centred at c with size s, rotated yaw radians about y; UVs 0-1 on each face.</summary>
        public void Box(P3 c, P3 s, Rgb col, double yaw = 0, float uvScale = 0)
        {
            float hx = s.X / 2, hy = s.Y / 2, hz = s.Z / 2;
            float cy = (float)Math.Cos(yaw), sy = (float)Math.Sin(yaw);
            P3 R(float x, float y, float z) => new P3(c.X + x * cy + z * sy, c.Y + y, c.Z - x * sy + z * cy);
            var p = new[] { R(-hx, -hy, -hz), R(hx, -hy, -hz), R(hx, hy, -hz), R(-hx, hy, -hz), R(-hx, -hy, hz), R(hx, -hy, hz), R(hx, hy, hz), R(-hx, hy, hz) };
            float ux = uvScale > 0 ? s.X / uvScale : 1, uy = uvScale > 0 ? s.Y / uvScale : 1, uz = uvScale > 0 ? s.Z / uvScale : 1;
            Quad(p[0], p[3], p[2], p[1], (0, 0), (0, uy), (ux, uy), (ux, 0), col);        // back (-z)
            Quad(p[5], p[6], p[7], p[4], (0, 0), (0, uy), (ux, uy), (ux, 0), col);        // front
            Quad(p[4], p[7], p[3], p[0], (0, 0), (0, uy), (uz, uy), (uz, 0), col);        // left
            Quad(p[1], p[2], p[6], p[5], (0, 0), (0, uy), (uz, uy), (uz, 0), col);        // right
            Quad(p[3], p[7], p[6], p[2], (0, 0), (0, uz), (ux, uz), (ux, 0), col);        // top
            Quad(p[0], p[1], p[5], p[4], (0, 0), (ux, 0), (ux, uz), (0, uz), col);        // bottom
        }

        /// <summary>
        /// A flat strip between two matching polylines (track units, mapped to metres) at height y (track units). u runs along
        /// the strip in metres / uTile, v goes 0 to vSpan across it.
        /// </summary>
        public static ArtMesh Strip(IList<Vec2> a, IList<Vec2> b, double y, Rgb col, double uTile = 0, float vSpan = 1, double u0 = 0)
        {
            var m = new ArtMesh();
            double run = u0;
            var up = new P3(0f, 1f, 0f);
            for (int i = 0; i < a.Count; i++)
            {
                if (i > 0) run += ((a[i] - a[i - 1]).Length + (b[i] - b[i - 1]).Length) / 2 * S;
                float u = uTile > 0 ? (float)(run / uTile) : (float)i / Math.Max(1, a.Count - 1);
                m.Add(M(a[i], y), up, u, 0, col);
                m.Add(M(b[i], y), up, u, vSpan, col);
            }
            for (int i = 0; i + 1 < a.Count; i++)
            {
                int p = i * 2;
                m.Tri(p, p + 2, p + 1); m.Tri(p + 1, p + 2, p + 3);
            }
            return m;
        }

        /// <summary>A strip between two lanes of the track from u0 to u1 (n segments, or one per ~0.5% of a lap).</summary>
        public static ArtMesh Ribbon(TrackLayout l, double laneA, double laneB, double y, Rgb col, double uTile = 0, float vSpan = 1, double u0 = 0, double u1 = 1, int n = 0)
        {
            if (n <= 0) n = Math.Max(8, (int)((u1 - u0) * (l.Track.IsPath ? 560 : 200)));
            var a = new Vec2[n + 1]; var b = new Vec2[n + 1];
            for (int i = 0; i <= n; i++) { double u = u0 + (u1 - u0) * i / n; a[i] = l.At(u, laneA).P; b[i] = l.At(u, laneB).P; }
            return Strip(a, b, y, col, uTile, vSpan);
        }

        /// <summary>A strip of half-width w (track units) along a polyline.</summary>
        public static ArtMesh Line(IList<Vec2> pts, double w, double y, Rgb col, double uTile = 0)
        {
            int n = pts.Count;
            var a = new Vec2[n]; var b = new Vec2[n];
            for (int i = 0; i < n; i++)
            {
                var d = pts[Math.Min(n - 1, i + 1)] - pts[Math.Max(0, i - 1)];
                double len = d.Length; if (len < 1e-9) len = 1;
                var nn = new Vec2(-d.Z / len, d.X / len);
                a[i] = pts[i] + nn * w; b[i] = pts[i] - nn * w;
            }
            return Strip(a, b, y, col, uTile);
        }

        /// <summary>A filled polygon as a fan round its centroid (the oval infields, which are convex). UVs are world metres / tile.</summary>
        public static ArtMesh Fan(IList<Vec2> ring, double y, Rgb col, double tile)
        {
            var m = new ArtMesh();
            int n = ring.Count;
            double cx = 0, cz = 0; foreach (var p in ring) { cx += p.X; cz += p.Z; }
            var up = new P3(0f, 1f, 0f);
            var c = new Vec2(cx / n, cz / n);
            m.Add(M(c, y), up, (float)(c.X * S / tile), (float)(c.Z * S / tile), col);
            for (int i = 0; i < n; i++) m.Add(M(ring[i], y), up, (float)(ring[i].X * S / tile), (float)(ring[i].Z * S / tile), col);
            for (int i = 0; i < n; i++) m.Tri(0, 1 + (i + 1) % n, 1 + i);
            return m;
        }

        /// <summary>
        /// Upright panels along polyline runs from y0 to y1 (track units). u = metres / uTile along the run, v 0-1 up. outward
        /// picks the face's normal (left of the run's direction when false); flipU runs the texture backwards, so text on it
        /// reads left to right for someone looking at the wall from the other side.
        /// </summary>
        public static ArtMesh Wall(List<List<Vec2>> runs, double y0, double y1, Rgb col, double uTile, bool outward = true, bool flipU = false)
        {
            var m = new ArtMesh();
            foreach (var run in runs)
            {
                double s = 0;
                for (int i = 0; i + 1 < run.Count; i++)
                {
                    double len = (run[i + 1] - run[i]).Length * S;
                    float ua = (float)(s / uTile), ub = (float)((s + len) / uTile);
                    if (flipU) { ua = -ua; ub = -ub; }
                    var a0 = M(run[i], y0); var a1 = M(run[i], y1); var b0 = M(run[i + 1], y0); var b1 = M(run[i + 1], y1);
                    if (outward) m.Quad(a0, a1, b1, b0, (ua, 0), (ua, 1), (ub, 1), (ub, 0), col);
                    else m.Quad(b0, b1, a1, a0, (ub, 0), (ub, 1), (ua, 1), (ua, 0), col);
                    s += len;
                }
            }
            return m;
        }

        /// <summary>A track-unit point at height y as metres.</summary>
        public static P3 M(Vec2 p, double y = 0) => new P3(p.X * S, y * S, p.Z * S);
    }

    /// <summary>How the engine should draw a piece: plain colour, or a texture (multiplied by the vertex colours).</summary>
    public sealed class ArtPart
    {
        public string Name;
        public ArtMesh Mesh;
        public ArtTex Tex;
        /// <summary>Unlit parts (the crowd, lights, glass glints) ignore the sun.</summary>
        public bool Unlit;
        public ArtPart(string name, ArtMesh mesh, ArtTex tex = null, bool unlit = false) { Name = name; Mesh = mesh; Tex = tex; Unlit = unlit; }
    }
}
