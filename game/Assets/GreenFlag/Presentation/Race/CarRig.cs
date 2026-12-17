using GreenFlag.View;
using UnityEngine;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// One car from the step 45 art (CarArt): the low-poly body for its kind (stock car, late model, kart, pace car) in its
    /// team's livery with its number and sponsor, and four wheels. The pace car gets a flashing light bar, your car a marker
    /// above it. Step 30: everything above the wheels sits on a sprung pivot that rolls, pitches and hops with the pose; damage
    /// crumples the nose and tail and scrapes the flanks; a card outcome glows under the car and a clean move trails speed
    /// streaks; the brake lights glow while braking (the tail lights are painted on).
    /// </summary>
    public sealed class CarRig
    {
        public readonly GameObject Root;
        readonly Transform sprung;
        readonly Material paint;
        readonly MeshRenderer[] bar = new MeshRenderer[2];
        readonly GameObject[] brake = new GameObject[2];
        readonly Transform marker, noseDent, tailDent, glow;
        readonly Transform[] scrape = new Transform[2], streak = new Transform[2];
        readonly MeshRenderer glowR;
        readonly Livery livery;
        readonly bool isPace;
        readonly float L, W, H, bodyH, ride;
        bool wrecked, braking;
        string glowKey;

        static readonly Rgb BrakeOn = Rgb.Hex("#ff3b3b"), Amber = Rgb.Hex("#ffb000"), Orange = Rgb.Hex("#ff6a00");
        static readonly Rgb Scrape = Rgb.Hex("#1a1a20"), Streak = Rgb.Hex("#e8eef8");
        static readonly Color WreckTint = new Color(0.45f, 0.47f, 0.52f);
        static readonly System.Collections.Generic.Dictionary<CarKind, Mesh> Bodies = new System.Collections.Generic.Dictionary<CarKind, Mesh>();
        static readonly System.Collections.Generic.Dictionary<(float, float), Mesh> WheelMeshes = new System.Collections.Generic.Dictionary<(float, float), Mesh>();

        public CarRig(Transform parent, CarPose pose, CarKind kind = CarKind.Stock)
        {
            isPace = pose.IsPace;
            if (isPace) kind = CarKind.Pace;
            livery = isPace ? Looks.PaceCar : Looks.Team(pose.Team);
            Root = new GameObject(isPace ? "Pace car" : "Car " + pose.Id);
            Root.transform.SetParent(parent, false);
            var t = Root.transform;
            L = CarArt.Len; W = CarArt.Wid; H = CarArt.Hgt;
            bodyH = H * 0.55f; ride = H * 0.12f;
            // the wheels stay on the ground; the body rolls and pitches over them about a point at axle height
            foreach (var (at, r, w) in CarArt.Wheels(kind))
            {
                var wheel = new GameObject("Wheel");
                wheel.transform.SetParent(t, false);
                wheel.transform.localPosition = new Vector3(at.X, at.Y, at.Z);
                if (!WheelMeshes.TryGetValue((r, w), out var wm) || wm == null) WheelMeshes[(r, w)] = wm = Kit.ToMesh(CarArt.Wheel(r, w), "Wheel");
                wheel.AddComponent<MeshFilter>().sharedMesh = wm;
                wheel.AddComponent<MeshRenderer>().sharedMaterial = Kit.ArtMat(CarArt.WheelTex);
            }
            sprung = new GameObject("Sprung").transform;
            sprung.SetParent(t, false);
            sprung.localPosition = new Vector3(0, CarArt.Pivot, 0);
            var s = sprung;
            float y0 = -CarArt.Pivot;   // child heights below are from the ground
            var body = new GameObject("Body");
            body.transform.SetParent(s, false);
            body.transform.localPosition = new Vector3(0, y0, 0);
            if (!Bodies.TryGetValue(kind, out var bm) || bm == null) Bodies[kind] = bm = Kit.ToMesh(CarArt.Body(kind), "Body " + kind);
            body.AddComponent<MeshFilter>().sharedMesh = bm;
            // each car has its own sheet (its number), so its material is its own and can be tinted when it is wrecked
            paint = Kit.ArtMat(CarArt.Livery(pose.Team, pose.Number, kind, null, isPace));
            body.AddComponent<MeshRenderer>().sharedMaterial = paint;
            for (int i = 0; i < 2; i++)
            {
                var bp = CarArt.BrakeLight(kind, i * 2 - 1);
                brake[i] = Kit.Box("Brake light", s, new Vector3(bp.X, y0 + bp.Y, bp.Z), new Vector3(W * 0.16f, H * 0.08f, 0.05f), BrakeOn);
                brake[i].SetActive(false);
            }
            if (isPace)
                for (int i = 0; i < 2; i++)
                    bar[i] = Kit.Box("Light bar", s, new Vector3((i * 2 - 1) * W * 0.2f, y0 + CarArt.RoofY(kind) + 0.12f, -L * 0.06f), new Vector3(W * 0.35f, 0.22f, 0.4f), Amber).GetComponent<MeshRenderer>();
            else
            {
                // damage: dark crumple blocks over the ends and scrape lines down the flanks, scaled by the zone's damage
                var dent = livery.Body.Shade(-0.55f);
                noseDent = Kit.Box("Nose damage", s, Vector3.zero, Vector3.one, dent).transform;
                tailDent = Kit.Box("Tail damage", s, Vector3.zero, Vector3.one, dent).transform;
                for (int i = 0; i < 2; i++)
                {
                    scrape[i] = Kit.Box("Scrape", s, new Vector3((i * 2 - 1) * (W / 2 + 0.01f), y0 + ride + bodyH * 0.55f, 0), new Vector3(0.02f, bodyH * 0.18f, L * 0.5f), Scrape).transform;
                    streak[i] = Kit.Box("Streak", t, Vector3.zero, Vector3.one, Streak).transform;
                }
                noseDent.gameObject.SetActive(false); tailDent.gameObject.SetActive(false);
                foreach (var x in scrape) x.gameObject.SetActive(false);
                foreach (var x in streak) x.gameObject.SetActive(false);
                glow = Kit.Box("Glow", t, new Vector3(0, 0.03f, 0), new Vector3(W * 1.7f, 0.02f, L * 1.35f), CarMotion.GlowSuccess).transform;
                glowR = glow.GetComponent<MeshRenderer>();
                glow.gameObject.SetActive(false);
            }
            if (pose.IsMe)
            {
                // a gold diamond floating over your car
                marker = Kit.Box("You", t, new Vector3(0, H * 2.6f, 0), Vector3.one * W * 0.55f, Looks.You).transform;
                marker.localRotation = Quaternion.Euler(45, 0, 45);
            }
        }

        public void Set(CarPose p, double time)
        {
            var t = Root.transform;
            t.localPosition = Kit.V(p.P, p.Lift);
            t.localRotation = Kit.Yaw(p.Yaw);
            // + roll = right side down (a clockwise turn about the forward axis seen from behind); + pitch = nose down
            sprung.localRotation = Quaternion.Euler((float)(p.Pitch * Mathf.Rad2Deg), 0, (float)(-p.Roll * Mathf.Rad2Deg));
            if (isPace)
            {
                // no fade in the Clean look's opaque materials: the pace car simply leaves once it has faded half way
                Root.SetActive(p.Alpha > 0.5);
                bool on = ((int)(time * 5)) % 2 == 0;
                bar[0].sharedMaterial = Kit.Mat(on ? Amber : Orange);
                bar[1].sharedMaterial = Kit.Mat(on ? Orange : Amber);
            }
            else
            {
                Dent(noseDent, p.Nose, 1);
                Dent(tailDent, p.Tail, -1);
                bool scraped = p.Side >= 1;
                for (int i = 0; i < 2; i++)
                {
                    scrape[i].gameObject.SetActive(scraped);
                    if (scraped) scrape[i].localScale = new Vector3(0.02f, bodyH * 0.18f, L * Mathf.Clamp(0.25f + (float)p.Side * 0.015f, 0.25f, 0.8f));
                    bool on = p.Streak > 0.02 && !p.Dnf;
                    streak[i].gameObject.SetActive(on);
                    if (on)
                    {
                        float len = L * (0.6f + 1.4f * (float)p.Streak);
                        streak[i].localScale = new Vector3(0.05f, 0.05f, len);
                        streak[i].localPosition = new Vector3((i * 2 - 1) * W * 0.55f, H * 0.5f, -L / 2 - len / 2 - 0.2f);
                    }
                }
                bool g = p.GlowA > 0.02;
                glow.gameObject.SetActive(g);
                if (g)
                {
                    string key = p.Glow.ToString();
                    if (key != glowKey) { glowKey = key; glowR.sharedMaterial = Kit.Mat(p.Glow); }
                    float k = 0.8f + 0.2f * (float)p.GlowA;
                    glow.localScale = new Vector3(W * 1.7f * k, 0.02f, L * 1.35f * k);
                }
            }
            if (p.Dnf != wrecked)
            {
                wrecked = p.Dnf;
                if (paint != null && paint.HasProperty("_Tint")) paint.SetColor("_Tint", wrecked ? WreckTint : Color.white);
            }
            if (p.Braking != braking)
            {
                braking = p.Braking;
                foreach (var b in brake) b.SetActive(braking);
            }
            if (marker != null)
            {
                marker.gameObject.SetActive(!p.Dnf);
                marker.localRotation = Quaternion.Euler(45, (float)(time * 90), 45);
            }
        }

        /// <summary>A crumple block over one end (dir 1 = nose, -1 = tail): deeper and lower the more damage the zone has.</summary>
        void Dent(Transform d, double amt, int dir)
        {
            bool on = amt >= 1;
            d.gameObject.SetActive(on);
            if (!on) return;
            // the slice's crumple: 5% of the length plus 0.6% per point, up to 26%
            float f = Mathf.Clamp(0.05f + (float)amt * 0.006f, 0, 0.26f), depth = L * f;
            float h = bodyH * (1.04f - f * 0.8f), y0 = -CarArt.Pivot;
            d.localScale = new Vector3(W * 1.02f, h, depth);
            d.localPosition = new Vector3(0, y0 + ride + h / 2, dir * (L / 2 - depth / 2 + 0.01f));
        }

        public void Destroy() => Object.Destroy(Root);
    }
}
