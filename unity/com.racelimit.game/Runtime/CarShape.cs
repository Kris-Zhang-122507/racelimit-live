using UnityEngine;

namespace RaceLimit
{
    // What's solid about a car: shapes that follow the bodywork, measured from each year's model — the nose and front wing,
    // the four wheels, the tub, sidepods and engine cover, the roll hoop, the rear wing, and the halo as bars you can see
    // through (three pieces a side and the pillar in front). It used to be one box, so noses went into the car ahead, wings
    // went through walls and there was nothing at all above the cockpit. Everything stays 25 cm or more off the road, so
    // kerbs and bumps never catch it: down there the suspension does the work.
    // The outline is the same car seen from above, for the Tecpro.
    public class CarShape : MonoBehaviour
    {
        struct Dim
        {
            public int year; public float axle, wheelR, half;    // half the wheelbase, the tyre's radius, half the car's width
            public float fwBack, fwFront, fwHalf, tip;           // front wing (from, to along the car; half its width) and the end of the nose
            public float rwBack, rwFront, rwHalf, rwTop;         // rear wing
            public float podHalf, podBack, podFront; public bool halo;
        }
        static readonly Dim[] dims =
        {
            new Dim { year = 1998, axle = 1.52f, wheelR = 0.33f, half = 0.88f, fwBack = 2.11f, fwFront = 2.55f, fwHalf = 0.71f, tip = 2.46f, rwBack = -2.63f, rwFront = -2.10f, rwHalf = 0.52f, rwTop = 1.0f, podHalf = 0.58f, podBack = -0.99f, podFront = 0.76f },
            new Dim { year = 2009, axle = 1.60f, wheelR = 0.33f, half = 0.87f, fwBack = 2.20f, fwFront = 2.73f, fwHalf = 0.91f, tip = 2.60f, rwBack = -2.79f, rwFront = -2.18f, rwHalf = 0.39f, rwTop = 1.12f, podHalf = 0.59f, podBack = -1.01f, podFront = 0.84f },
            new Dim { year = 2014, axle = 1.70f, wheelR = 0.33f, half = 0.87f, fwBack = 2.35f, fwFront = 2.88f, fwHalf = 0.84f, tip = 2.81f, rwBack = -2.89f, rwFront = -2.28f, rwHalf = 0.40f, rwTop = 1.12f, podHalf = 0.59f, podBack = -0.95f, podFront = 0.94f },
            new Dim { year = 2017, axle = 1.80f, wheelR = 0.33f, half = 1.00f, fwBack = 2.38f, fwFront = 3.02f, fwHalf = 0.99f, tip = 2.95f, rwBack = -3.11f, rwFront = -2.37f, rwHalf = 0.50f, rwTop = 1.04f, podHalf = 0.60f, podBack = -1.10f, podFront = 1.00f, halo = true },
            new Dim { year = 2022, axle = 1.80f, wheelR = 0.362f, half = 0.99f, fwBack = 2.39f, fwFront = 3.18f, fwHalf = 0.98f, tip = 3.17f, rwBack = -3.02f, rwFront = -2.40f, rwHalf = 0.55f, rwTop = 1.05f, podHalf = 0.66f, podBack = -1.15f, podFront = 0.76f, halo = true },
            new Dim { year = 2026, axle = 1.70f, wheelR = 0.352f, half = 0.95f, fwBack = 2.42f, fwFront = 3.03f, fwHalf = 0.945f, tip = 2.93f, rwBack = -2.46f, rwFront = -1.93f, rwHalf = 0.57f, rwTop = 0.96f, podHalf = 0.68f, podBack = -1.01f, podFront = 0.95f, halo = true },
        };
        static Dim For(int year) { var best = dims[dims.Length - 1]; int d = 9999; foreach (var q in dims) if (Mathf.Abs(q.year - year) < d) { d = Mathf.Abs(q.year - year); best = q; } return best; }
        public static float Length(int year) { var d = For(year); return Mathf.Max(d.fwFront, d.tip) - d.rwBack; }
        public static float Width(int year) { return For(year).half * 2f; }

        [System.NonSerialized] public int year;
        [System.NonSerialized] public Vector3[] outline = new Vector3[0]; // the car's edge seen from above: the points that reach a barrier first
        Transform root; static PhysicsMaterial mat;

        // on a car (the player's or another's); again when it becomes another year's car
        public static CarShape Build(GameObject car, int year)
        {
            var d = For(year); var cs = car.GetComponent<CarShape>();
            if (cs != null && cs.root != null && cs.year == d.year) return cs;
            if (cs == null) cs = car.AddComponent<CarShape>();
            foreach (var b in car.GetComponents<BoxCollider>()) { b.enabled = false; Destroy(b); } // (the old single box)
            if (cs.root != null) Destroy(cs.root.gameObject);
            cs.year = d.year; cs.Make(d); return cs;
        }

        void Make(Dim d)
        {
            // (it slides along barriers rather than sticking to them)
            if (mat == null) mat = new PhysicsMaterial("RL_Car") { dynamicFriction = 0.15f, staticFriction = 0.15f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Average };
            root = new GameObject("RL_Shape").transform; root.gameObject.layer = gameObject.layer; root.SetParent(transform, false);
            float zr = -d.axle, ck = d.axle - 1.55f;                       // (the driver's seat)
            // the body
            Box("Tub", 0.31f, 0.30f, 0.66f, d.podFront - 0.15f, d.axle + 0.35f);
            Bar("Nose", new Vector3(0, 0.43f, d.axle + 0.2f), new Vector3(0, 0.39f, d.tip - 0.12f), 0.12f);
            Box("Pods", d.podHalf, 0.30f, 0.60f, d.podBack, d.podFront);
            Box("Gearbox", 0.2f, 0.28f, 0.55f, d.rwBack + 0.1f, d.podBack + 0.1f);
            Box("Cover", 0.15f, 0.55f, 0.88f, zr + 0.35f, ck - 0.4f);
            Box("Cockpit", 0.27f, 0.55f, 0.74f, ck - 0.45f, ck + 0.5f);
            Box("Hoop", 0.1f, 0.8f, 1.03f, ck - 0.66f, ck - 0.4f);
            // the wings
            Bar("FrontWing", new Vector3(-d.fwHalf + 0.09f, 0.36f, d.fwFront - 0.3f), new Vector3(d.fwHalf - 0.09f, 0.36f, d.fwFront - 0.3f), 0.09f);
            Box("RearWing", d.rwHalf, 0.42f, d.rwTop, d.rwBack, d.rwFront);
            // the wheels: rounded along the car, so they roll off a wall or another wheel instead of catching
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { d.axle, zr })
                Bar("Wheel", new Vector3(s * (d.half - 0.14f), 0.42f, z - d.wheelR + 0.14f), new Vector3(s * (d.half - 0.14f), 0.42f, z + d.wheelR - 0.14f), 0.14f);
            // the halo: the hoop round the driver's head (open in the middle) on its pillar
            if (d.halo)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Bar("Halo", new Vector3(s * 0.235f, 0.66f, ck - 0.45f), new Vector3(s * 0.284f, 0.87f, ck - 0.27f), 0.034f);
                    Bar("Halo", new Vector3(s * 0.286f, 0.88f, ck - 0.26f), new Vector3(s * 0.264f, 0.918f, ck + 0.17f), 0.03f);
                    Bar("Halo", new Vector3(s * 0.262f, 0.918f, ck + 0.17f), new Vector3(s * 0.03f, 0.93f, ck + 0.41f), 0.03f);
                }
                Bar("Halo", new Vector3(0, 0.925f, ck + 0.42f), new Vector3(0, 0.68f, ck + 0.7f), 0.026f);
            }
            float w = d.half, r = d.wheelR;
            outline = new[] {
                new Vector3(0, 0, Mathf.Max(d.tip, d.fwFront)), new Vector3(d.fwHalf, 0, d.fwFront - 0.25f), new Vector3(-d.fwHalf, 0, d.fwFront - 0.25f),
                new Vector3(w, 0, d.axle + r * 0.6f), new Vector3(-w, 0, d.axle + r * 0.6f), new Vector3(w, 0, zr - r * 0.6f), new Vector3(-w, 0, zr - r * 0.6f),
                new Vector3(d.rwHalf, 0, d.rwBack), new Vector3(-d.rwHalf, 0, d.rwBack) };
        }

        GameObject Part(string n) { var g = new GameObject("RL_" + n); g.layer = gameObject.layer; g.transform.SetParent(root, false); return g; }
        void Box(string n, float half, float y0, float y1, float z0, float z1)
        {
            if (z1 - z0 < 0.05f) return;
            var b = Part(n).AddComponent<BoxCollider>(); b.center = new Vector3(0, (y0 + y1) / 2, (z0 + z1) / 2); b.size = new Vector3(half * 2, y1 - y0, z1 - z0); b.sharedMaterial = mat;
        }
        // a round bar from a to b
        void Bar(string n, Vector3 a, Vector3 b, float r)
        {
            var g = Part(n); Vector3 d = b - a; g.transform.localPosition = (a + b) / 2; g.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, d.normalized);
            var c = g.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = r; c.height = d.magnitude + 2 * r; c.sharedMaterial = mat;
        }
    }
}
