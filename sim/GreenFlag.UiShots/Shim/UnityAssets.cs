// Textures, fonts (advances and line height read from the TTF files the game ships), keys and a camera for the shim.
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEngine
{
    public class Texture : Object
    {
        public virtual int width { get; protected set; }
        public virtual int height { get; protected set; }
        public FilterMode filterMode = FilterMode.Bilinear;
        public TextureWrapMode wrapMode;
        public HideFlags hideFlags;
        public int anisoLevel;
    }

    /// <summary>RGBA32 pixels, row 0 at the bottom as in Unity.</summary>
    public sealed class Texture2D : Texture
    {
        public byte[] Px;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false) { width = w; height = h; Px = new byte[w * h * 4]; }
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) : this(w, h, f, mips) { }
        public void LoadRawTextureData(byte[] d) => Array.Copy(d, Px, Math.Min(d.Length, Px.Length));
        public void SetPixels32(Color32[] c) { for (int i = 0; i < c.Length && i * 4 < Px.Length; i++) { Px[i * 4] = c[i].r; Px[i * 4 + 1] = c[i].g; Px[i * 4 + 2] = c[i].b; Px[i * 4 + 3] = c[i].a; } }
        public void SetPixels(Color[] c) { var k = new Color32[c.Length]; for (int i = 0; i < c.Length; i++) k[i] = c[i]; SetPixels32(k); }
        public void SetPixel(int x, int y, Color c) { Color32 k = c; int i = (y * width + x) * 4; Px[i] = k.r; Px[i + 1] = k.g; Px[i + 2] = k.b; Px[i + 3] = k.a; }
        public void Apply(bool mips = true, bool noLonger = false) { }
        public static Texture2D whiteTexture { get { var t = new Texture2D(1, 1); t.Px = new byte[] { 255, 255, 255, 255 }; return t; } }
    }

    public sealed class RenderTexture : Texture { }
    public sealed class Material : Object { }
    public sealed class Shader : Object { }
    public class Component : Object { }
    public sealed class Transform : Component { }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public struct CharacterInfo { public int advance; public int index; public int size; }

    /// <summary>A TTF font: advances and the line height from the file's hmtx, cmap and hhea tables (as Unity's dynamic font).</summary>
    public sealed class Font : Object
    {
        public readonly string File;
        public int fontSize = 16;
        int upem, ascent, descent, gap;
        readonly Dictionary<int, int> glyphOf = new Dictionary<int, int>();
        int[] adv;

        public Font(string file)
        {
            File = file;
            name = Path.GetFileNameWithoutExtension(file);
            Parse(System.IO.File.ReadAllBytes(file));
        }

        public int lineHeight => (int)Math.Round((ascent - descent + gap) * (double)fontSize / upem);
        public int ascent_ => ascent;

        public void RequestCharactersInTexture(string s, int size = 0, FontStyle st = FontStyle.Normal) { }

        public bool GetCharacterInfo(char ch, out CharacterInfo ci, int size = 0, FontStyle st = FontStyle.Normal)
        {
            ci = default;
            if (!glyphOf.TryGetValue(ch, out var g)) return false;
            int a = adv[Math.Min(g, adv.Length - 1)];
            ci.advance = (int)Math.Round(a * (double)(size > 0 ? size : fontSize) / upem);
            ci.size = size;
            return true;
        }

        public bool HasCharacter(char c) => glyphOf.ContainsKey(c);

        static int U16(byte[] b, int o) => (b[o] << 8) | b[o + 1];
        static short S16(byte[] b, int o) => (short)U16(b, o);
        static int U32(byte[] b, int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];

        void Parse(byte[] b)
        {
            int n = U16(b, 4);
            var tables = new Dictionary<string, int>();
            for (int i = 0; i < n; i++)
            {
                int o = 12 + i * 16;
                tables[System.Text.Encoding.ASCII.GetString(b, o, 4)] = U32(b, o + 8);
            }
            upem = U16(b, tables["head"] + 18);
            int hh = tables["hhea"];
            ascent = S16(b, hh + 4); descent = S16(b, hh + 6); gap = S16(b, hh + 8);
            int nMetrics = U16(b, hh + 34);
            int nGlyphs = U16(b, tables["maxp"] + 4);
            adv = new int[nGlyphs];
            int hm = tables["hmtx"];
            for (int g = 0; g < nGlyphs; g++) adv[g] = g < nMetrics ? U16(b, hm + g * 4) : adv[nMetrics - 1];
            // cmap format 4 (BMP)
            int cm = tables["cmap"];
            int nt = U16(b, cm + 2);
            for (int i = 0; i < nt; i++)
            {
                int pid = U16(b, cm + 4 + i * 8), eid = U16(b, cm + 6 + i * 8), off = U32(b, cm + 8 + i * 8);
                int t = cm + off;
                if (U16(b, t) != 4 || !(pid == 3 && eid == 1 || pid == 0)) continue;
                int segX2 = U16(b, t + 6), seg = segX2 / 2;
                int ends = t + 14, starts = ends + segX2 + 2, deltas = starts + segX2, ranges = deltas + segX2;
                for (int s = 0; s < seg; s++)
                {
                    int end = U16(b, ends + s * 2), start = U16(b, starts + s * 2), delta = S16(b, deltas + s * 2), ro = U16(b, ranges + s * 2);
                    for (int c = start; c <= end && c != 0xFFFF; c++)
                    {
                        int g;
                        if (ro == 0) g = (c + delta) & 0xFFFF;
                        else { int gi = ranges + s * 2 + ro + (c - start) * 2; g = U16(b, gi); if (g != 0) g = (g + delta) & 0xFFFF; }
                        if (g != 0) glyphOf[c] = g;
                    }
                }
                break;
            }
        }
    }

    public static class Resources
    {
        /// <summary>The game's Resources folder (UiShots sets it).</summary>
        public static string Root;
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        public static T Load<T>(string path) where T : Object
        {
            if (typeof(T) == typeof(Font))
            {
                if (!fonts.TryGetValue(path, out var f))
                {
                    string file = Path.Combine(Root, path + ".ttf");
                    f = System.IO.File.Exists(file) ? new Font(file) : null;
                    fonts[path] = f;
                }
                return f as T;
            }
            return null;
        }
    }

    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        LeftBracket = 91, RightBracket = 93,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        KeypadEnter = 271, UpArrow = 273, DownArrow = 274, RightArrow = 275, LeftArrow = 276,
        RightShift = 303, LeftShift = 304,
    }

    public static class Input
    {
        public static bool GetKey(KeyCode k) => false;
        public static bool GetKeyDown(KeyCode k) => false;
        public static Vector3 mousePosition => Vector3.zero;
    }

    /// <summary>A pinhole camera (eye, look-at, vertical field of view), as the software preview renders the race.</summary>
    public sealed class Camera : Object
    {
        public Vector3 Eye, At;
        public float fieldOfView = 50, aspect = 16f / 9f;

        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var f = Norm(Sub(At, Eye));
            var r = Norm(Cross(new Vector3(0, 1, 0), f));
            var u = Cross(f, r);
            var d = Sub(p, Eye);
            float z = Dot(d, f);
            if (z <= 0.01f) return new Vector3(0, 0, -1);
            float t = (float)Math.Tan(fieldOfView * Math.PI / 360);
            float x = Dot(d, r) / (z * t * aspect), y = Dot(d, u) / (z * t);
            return new Vector3(0.5f + x / 2, 0.5f + y / 2, z);
        }

        static Vector3 Sub(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        static Vector3 Norm(Vector3 a) { float m = (float)Math.Sqrt(Dot(a, a)); return new Vector3(a.x / m, a.y / m, a.z / m); }
    }
}
