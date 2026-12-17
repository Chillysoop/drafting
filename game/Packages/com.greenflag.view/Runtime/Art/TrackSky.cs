using System;
using GreenFlag.Sim;

namespace GreenFlag.View
{
    /// <summary>The light a race is drawn in: the sky colour, the flat ambient and the one directional light (the sun by day, the
    /// floodlights at night), plus whether the track is wet. The engine (RaceView) and the harness's preview renderer both read it.</summary>
    public readonly struct SceneLight
    {
        public readonly Rgb Sky, Ambient, Sun;
        /// <summary>Unit vector pointing toward the light, in art space (y up).</summary>
        public readonly P3 ToSun;
        /// <summary>The light's direction as Unity Euler angles (pitch, yaw), for the scene's Light.</summary>
        public readonly float Pitch, Yaw;
        public readonly bool Night, Wet;

        public SceneLight(Rgb sky, Rgb ambient, Rgb sun, float pitch, float yaw, bool night, bool wet)
        {
            Sky = sky; Ambient = ambient; Sun = sun; Pitch = pitch; Yaw = yaw; Night = night; Wet = wet;
            double p = pitch * Math.PI / 180, y = yaw * Math.PI / 180;
            // Unity: forward of Euler(pitch, yaw, 0); the light shines along forward, so toward the light is -forward
            ToSun = new P3(-Math.Cos(p) * Math.Sin(y), Math.Sin(p), -Math.Cos(p) * Math.Cos(y)).Normalized;
        }
    }

    /// <summary>Board Q168: day, night and rain light for a track. Day is step 45's sun (Euler 52, -35, intensity 1.15, ambient
    /// 0.52/0.54/0.58). Night is a near-black sky, a low blue ambient and white floodlight from high overhead; the lamps on the light
    /// towers glow (TrackArt makes them unlit). Rain is a grey overcast sky, a soft sun and a wet track (darker, shiny asphalt in
    /// TrackArt, rain streaks over the view from RainLayer).</summary>
    public static class TrackSky
    {
        public static SceneLight For(TrackDef t, LookDef look)
        {
            var cond = t?.Cond ?? TrackCond.Day;
            bool tv = look != null && look.Broadcast;
            switch (cond)
            {
                case TrackCond.Night:
                    return new SceneLight(Rgb.Hex(tv ? "#0a1230" : "#070b18"), new Rgb(0.17f, 0.19f, 0.28f), new Rgb(1.0f, 0.95f, 0.84f, 1f).Scale(0.95f), 74, -20, true, false);
                case TrackCond.Rain:
                    return new SceneLight(Rgb.Hex(tv ? "#5f6b7d" : "#6b7480"), new Rgb(0.55f, 0.58f, 0.63f), new Rgb(0.85f, 0.88f, 0.95f).Scale(0.42f), 60, -35, false, true);
                default:
                    return new SceneLight(look != null ? look.Sky : Rgb.Hex("#1c2f52"), new Rgb(0.52f, 0.54f, 0.58f), new Rgb(1.15f, 1.15f, 1.15f), 52, -35, false, false);
            }
        }
    }

    /// <summary>Board Q168: the rain over the view on a wet track, a tile of thin slanted streaks drawn over the 3D view (under the
    /// HUD and the broadcast layer). Tile it about one texel per two screen pixels; the engine scrolls it down each frame.</summary>
    public static class RainLayer
    {
        public static ArtTex Streaks()
        {
            const int n = 128;
            var t = new ArtTex("Rain", n, n, new Rgb(0, 0, 0, 0)) { Repeat = true, Smooth = true };
            uint s = 7;
            uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
            for (int k = 0; k < 70; k++)
            {
                int x0 = (int)(Next() % n), y0 = (int)(Next() % n), len = 6 + (int)(Next() % 12);
                float a = 0.10f + (Next() % 100) / 100f * 0.16f;
                for (int i = 0; i < len; i++)
                {
                    int x = ((x0 - i / 4) % n + n) % n, y = ((y0 - i) % n + n) % n;
                    t.Put(x, y, new Rgb(0.85f, 0.9f, 1f, a));
                }
            }
            return t;
        }

        /// <summary>How fast the streaks fall, in screen heights a second.</summary>
        public const float Fall = 1.6f;
    }
}
