using System;
using System.IO;
using System.IO.Compression;
using GreenFlag.View;

namespace GreenFlag.Harness
{
    /// <summary>
    /// A small software renderer for the step 45 art previews: draws the same ArtParts the engine builds (textured, vertex
    /// coloured, lit by the scene's sun with flat ambient, alpha-tested cut-outs) from the race camera, so the art can be
    /// reviewed without the Unity editor. It is a preview, not the engine: no shadows, no URP lighting model.
    /// </summary>
    public sealed class Raster
    {
        public readonly int W, H;
        readonly float[] rgb;
        readonly float[] z;
        // camera
        P3 eye, fwd, right, up;
        float focal;
        const float Near = 0.5f;
        // the scene light (TrackSky: by day RaceView's sun, Euler(52, -35, 0), intensity 1.15, flat ambient 0.52/0.54/0.58)
        P3 ToSun = TrackSky.For(null, null).ToSun;
        Rgb Ambient = TrackSky.For(null, null).Ambient, SunC = TrackSky.For(null, null).Sun;

        /// <summary>Board Q168: light the scene as a track's conditions say (night floodlights, rain overcast).</summary>
        public void Light(SceneLight l) { ToSun = l.ToSun; Ambient = l.Ambient; SunC = l.Sun; }

        public Raster(int w, int h, Rgb clear)
        {
            W = w; H = h; rgb = new float[w * h * 3]; z = new float[w * h];
            for (int i = 0; i < w * h; i++) { rgb[i * 3] = clear.R; rgb[i * 3 + 1] = clear.G; rgb[i * 3 + 2] = clear.B; z[i] = float.MaxValue; }
        }

        public void Camera(P3 eyeAt, P3 lookAt, double fovY)
        {
            eye = eyeAt;
            fwd = (lookAt - eyeAt).Normalized;
            right = P3.Cross(new P3(0f, 1f, 0f), fwd).Normalized;
            up = P3.Cross(fwd, right);
            focal = (float)(H / 2 / Math.Tan(fovY * Math.PI / 360));
        }

        /// <summary>Draws a part moved by a transform (local point to world point, local normal to world normal).</summary>
        public void Draw(ArtPart part, Func<P3, P3> toWorld = null, Func<P3, P3> nToWorld = null, Rgb? tint = null)
        {
            var m = part.Mesh; var tex = part.Tex;
            int n = m.Count;
            var cv = new P3[n]; var lit = new Rgb[n];
            for (int i = 0; i < n; i++)
            {
                var wp = toWorld != null ? toWorld(m.V[i]) : m.V[i];
                var wn = nToWorld != null ? nToWorld(m.N[i]) : m.N[i];
                var d = wp - eye;
                cv[i] = new P3(P3.Dot(d, right), P3.Dot(d, up), P3.Dot(d, fwd));
                // two-sided: light the side facing the camera
                if (P3.Dot(wn, d) > 0) wn = wn * -1;
                float k = part.Unlit ? 1 : Math.Max(0, P3.Dot(wn, ToSun));
                var c = m.C[i];
                if (tint.HasValue) c = new Rgb(c.R * tint.Value.R, c.G * tint.Value.G, c.B * tint.Value.B, c.A);
                lit[i] = part.Unlit ? c : new Rgb(c.R * (Ambient.R + SunC.R * k), c.G * (Ambient.G + SunC.G * k), c.B * (Ambient.B + SunC.B * k), c.A);
            }
            for (int t = 0; t + 2 < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2];
                ClipDraw(new[] { V(cv[a], m.UV[a], lit[a]), V(cv[b], m.UV[b], lit[b]), V(cv[c], m.UV[c], lit[c]) }, tex);
            }
        }

        struct Vx { public P3 P; public float U, V; public Rgb C; }
        static Vx V(P3 p, (float u, float v) uv, Rgb c) => new Vx { P = p, U = uv.u, V = uv.v, C = c };

        static Vx Lerp(Vx a, Vx b, float f) => new Vx
        {
            P = a.P + (b.P - a.P) * f, U = a.U + (b.U - a.U) * f, V = a.V + (b.V - a.V) * f,
            C = new Rgb(a.C.R + (b.C.R - a.C.R) * f, a.C.G + (b.C.G - a.C.G) * f, a.C.B + (b.C.B - a.C.B) * f, a.C.A + (b.C.A - a.C.A) * f),
        };

        void ClipDraw(Vx[] tri, ArtTex tex)
        {
            int inside = 0; foreach (var v in tri) if (v.P.Z > Near) inside++;
            if (inside == 0) return;
            if (inside == 3) { Fill(tri[0], tri[1], tri[2], tex); return; }
            var poly = new System.Collections.Generic.List<Vx>();
            for (int i = 0; i < 3; i++)
            {
                var a = tri[i]; var b = tri[(i + 1) % 3];
                bool ai = a.P.Z > Near, bi = b.P.Z > Near;
                if (ai) poly.Add(a);
                if (ai != bi) poly.Add(Lerp(a, b, (Near - a.P.Z) / (b.P.Z - a.P.Z)));
            }
            for (int i = 1; i + 1 < poly.Count; i++) Fill(poly[0], poly[i], poly[i + 1], tex);
        }

        void Fill(Vx a, Vx b, Vx c, ArtTex tex)
        {
            // project
            float ax = W / 2f + a.P.X / a.P.Z * focal, ay = H / 2f - a.P.Y / a.P.Z * focal;
            float bx = W / 2f + b.P.X / b.P.Z * focal, by = H / 2f - b.P.Y / b.P.Z * focal;
            float cx = W / 2f + c.P.X / c.P.Z * focal, cy = H / 2f - c.P.Y / c.P.Z * focal;
            float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            if (Math.Abs(area) < 1e-6f) return;
            int x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, Math.Min(bx, cx)))), x1 = Math.Min(W - 1, (int)Math.Ceiling(Math.Max(ax, Math.Max(bx, cx))));
            int y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, cy)))), y1 = Math.Min(H - 1, (int)Math.Ceiling(Math.Max(ay, Math.Max(by, cy))));
            float iza = 1 / a.P.Z, izb = 1 / b.P.Z, izc = 1 / c.P.Z;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) / area;
                    float w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) / area;
                    float w2 = 1 - w0 - w1;
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    float iz = w0 * iza + w1 * izb + w2 * izc, depth = 1 / iz;
                    int i = y * W + x;
                    if (depth >= z[i]) continue;
                    float f0 = w0 * iza * depth, f1 = w1 * izb * depth, f2 = w2 * izc * depth;
                    float r = a.C.R * f0 + b.C.R * f1 + c.C.R * f2, g = a.C.G * f0 + b.C.G * f1 + c.C.G * f2, bl = a.C.B * f0 + b.C.B * f1 + c.C.B * f2;
                    if (tex != null)
                    {
                        float u = a.U * f0 + b.U * f1 + c.U * f2, v = a.V * f0 + b.V * f1 + c.V * f2;
                        var s = tex.Sample(u, v);
                        if (tex.Cutout && s.A < 0.5f) continue;
                        r *= s.R; g *= s.G; bl *= s.B;
                    }
                    z[i] = depth;
                    rgb[i * 3] = r; rgb[i * 3 + 1] = g; rgb[i * 3 + 2] = bl;
                }
        }

        /// <summary>Blends an image over the frame, stretched to a rectangle (top-left x, y in pixels), or tiled 1:1 when tile is set.</summary>
        public void Overlay(ArtTex t, int x, int y, int w, int h, bool tile = false)
        {
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int X = x + i, Y = y + j;
                    if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                    var s = tile ? t.Get(i % t.W, t.H - 1 - j % t.H) : t.Sample((i + 0.5) / w, 1 - (j + 0.5) / h);
                    if (s.A <= 0) continue;
                    int k = (Y * W + X) * 3;
                    rgb[k] = rgb[k] * (1 - s.A) + s.R * s.A; rgb[k + 1] = rgb[k + 1] * (1 - s.A) + s.G * s.A; rgb[k + 2] = rgb[k + 2] * (1 - s.A) + s.B * s.A;
                }
        }

        public void Rect(int x, int y, int w, int h, Rgb c)
        {
            for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++)
                for (int i = Math.Max(0, x); i < Math.Min(W, x + w); i++)
                {
                    int k = (j * W + i) * 3; float a = c.A;
                    rgb[k] = rgb[k] * (1 - a) + c.R * a; rgb[k + 1] = rgb[k + 1] * (1 - a) + c.G * a; rgb[k + 2] = rgb[k + 2] * (1 - a) + c.B * a;
                }
        }

        public void SavePng(string path) => Png.Write(path, W, H, (x, y) =>
        {
            int k = (y * W + x) * 3;
            return (Byte(rgb[k]), Byte(rgb[k + 1]), Byte(rgb[k + 2]));
        });

        static byte Byte(float f) => (byte)Math.Max(0, Math.Min(255, (int)(f * 255 + 0.5f)));
    }

    /// <summary>A minimal PNG writer (RGB, no filtering).</summary>
    public static class Png
    {
        public static void Write(string path, int w, int h, Func<int, int, (byte r, byte g, byte b)> px)
        {
            var raw = new byte[(w * 3 + 1) * h];
            int o = 0;
            for (int y = 0; y < h; y++)
            {
                raw[o++] = 0;
                for (int x = 0; x < w; x++) { var p = px(x, y); raw[o++] = p.r; raw[o++] = p.g; raw[o++] = p.b; }
            }
            using var fs = File.Create(path);
            fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var ihdr = new byte[13];
            BE(ihdr, 0, w); BE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 2;
            Chunk(fs, "IHDR", ihdr);
            using (var ms = new MemoryStream())
            {
                using (var zs = new ZLibStream(ms, CompressionLevel.Fastest, true)) zs.Write(raw);
                Chunk(fs, "IDAT", ms.ToArray());
            }
            Chunk(fs, "IEND", Array.Empty<byte>());
        }

        /// <summary>Writes an ArtTex as it would look on screen (row 0 at the bottom), alpha over a checker.</summary>
        public static void Write(string path, ArtTex t, int scale = 1) => Write(path, t.W * scale, t.H * scale, (x, y) =>
        {
            var c = t.Get(x / scale, t.H - 1 - y / scale);
            float bg = ((x / 8 + y / 8) % 2 == 0) ? 0.35f : 0.45f;
            float r = c.R * c.A + bg * (1 - c.A), g = c.G * c.A + bg * (1 - c.A), b = c.B * c.A + bg * (1 - c.A);
            return ((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
        });

        static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

        static void Chunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
            var td = new byte[4 + data.Length];
            for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
            Array.Copy(data, 0, td, 4, data.Length);
            s.Write(td);
            var crc = new byte[4]; BE(crc, 0, (int)Crc(td)); s.Write(crc);
        }

        static uint[] table;
        static uint Crc(byte[] d)
        {
            if (table == null)
            {
                table = new uint[256];
                for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; }
            }
            uint crc = 0xffffffffu;
            foreach (byte b in d) crc = table[(crc ^ b) & 0xff] ^ (crc >> 8);
            return crc ^ 0xffffffffu;
        }
    }
}
