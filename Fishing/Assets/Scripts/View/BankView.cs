using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;

namespace Fishing.View
{
    /// <summary>A rod that nobody holds: it lies on its rest at the water with an alarm under it, and nods when a fish pulls. One's own second rod, or that of a friend.</summary>
    public sealed class BankView
    {
        const int Nodes = 20;
        readonly GameObject root = new GameObject("second rod"), handle, blank; readonly Transform sticks; readonly Transform[] heads = new Transform[2]; readonly Material[] lamps = new Material[2]; readonly Transform bobbin; readonly Mesh rod = new Mesh { name = "second blank" }, line = new Mesh { name = "second line" }; readonly Shape shape = new Shape();
        readonly List<Vector3> nodes = new List<Vector3>(), p = new List<Vector3>(); readonly List<float> thick = new List<float>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>(); float pull, beeps, lit; public Vector3 Tip { get; private set; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public BankView(string rodId, string reelId)
        {
            handle = new GameObject("handle"); handle.transform.SetParent(root.transform, false); RodView.Handle(handle.transform); rod.MarkDynamic(); line.MarkDynamic(); blank = Landscape.Still("blank", rod, Art.Plain(new Color(0.035f, 0.045f, 0.05f), 0.28f), root.transform); Landscape.Still("line", line, Art.Line(new Color(0.8f, 0.84f, 0.8f, 1)), root.transform, false);
            if (reelId != null) Goods.Paint(handle.transform, blank, rodId, reelId); sticks = Rigs.Rest(root.transform); for (int i = 0; i < 2; i++) (heads[i], lamps[i]) = Rigs.Alarm(root.transform); bobbin = Rigs.Bobbin(root.transform);
        }

        /// <summary>A short call when a fish touches the bait.</summary>
        public void Beep(Sound sound, float loud) { lit = 0.18f; sound.Call(heads[0].position, loud); }

        /// <param name="nods">Metres that the tip is pulled, as with the rod in the hands.</param>
        /// <param name="calls">A fish has the bait.</param>
        public void Show(float dt, Camera eye, Sound sound, Rod kind, Vector3 grip, Quaternion turn, Vector3 end, float nods, bool calls)
        {
            if (calls && (beeps -= dt) < 0) { beeps = 0.42f; Beep(sound, 0.7f); } else if (!calls) beeps = 0; lit -= dt;
            var axis = turn * Vector3.forward; Vector3 tip = grip + axis * kind.Length, way = (end - tip).normalized; pull = Mathf.Lerp(pull, 0.16f + Mathf.Clamp(nods * 9, -0.14f, 1.9f), 1 - Mathf.Exp(-dt * 14)); float k = 0.88f * kind.Give / 0.34f * Mathf.Min(1.7f, pull / kind.Load) + 0.012f, step = (kind.Length - 0.26f) / Nodes; var side = way - axis * Vector3.Dot(way, axis); nodes.Clear(); thick.Clear(); var at = grip + axis * 0.26f;
            for (int i = 0; i <= Nodes; i++) { float u = i / (float)Nodes; nodes.Add(at); thick.Add(Mathf.Lerp(0.0060f + 0.00035f * kind.Load, 0.0011f, Mathf.Pow(u, 0.85f))); at += (axis + side * (k * 1.25f * Mathf.Pow(u, 1.6f))).normalized * step; } Tip = nodes[Nodes];
            handle.transform.SetPositionAndRotation(grip, turn); shape.P.Clear(); shape.N.Clear(); shape.U.Clear(); shape.T.Clear(); shape.Tube(nodes, thick, 8); rod.Clear(); rod.SetVertices(shape.P); rod.SetNormals(shape.N); rod.SetUVs(0, shape.U); rod.SetTriangles(shape.T, 0);
            Rigs.Stand(sticks, grip, turn); for (int i = 0; i < 2; i++) { heads[i].SetPositionAndRotation(sticks.GetChild(i * 2 + 1).position, Quaternion.Euler(0, turn.eulerAngles.y, 0)); lamps[i].SetColor("_Tint", i == 1 && lit > 0 ? new Color(6, 0.35f, 0.15f) : new Color(0.30f, 0.03f, 0.02f)); }
            // The bobbin hangs on the line between the reel and the first ring, and climbs when the line runs out.
            bobbin.SetPositionAndRotation(grip + turn * V(0, -0.020f - 0.10f * (1 - Mathf.Clamp01(nods * 7)), 0.62f), Quaternion.Euler(0, turn.eulerAngles.y, 0)); Line(eye, end);
        }

        void Line(Camera eye, Vector3 end)
        {
            p.Clear(); c.Clear(); t.Clear(); var from = eye.transform.position; float pixel = 2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Max(200, eye.pixelHeight); const int n = 16; float sag = 0.02f * Vector3.Distance(Tip, end); Vector3 On(int i) { float u = i / (float)n; return Vector3.Lerp(Tip, end, u) + Vector3.down * (4 * u * (1 - u) * sag); }
            for (int i = 0; i <= n; i++) { var x = On(i); var to = x - from; var side = Vector3.Cross(On(Mathf.Min(n, i + 1)) - On(Mathf.Max(0, i - 1)), to).normalized * (Mathf.Max(0.0004f, pixel * to.magnitude * 0.9f) * 0.5f); p.Add(x - side); p.Add(x + side); var col = new Color(1, 1, 1, 0.34f); c.Add(col); c.Add(col); if (i > 0) { int k = i * 2; t.Add(k - 2); t.Add(k - 1); t.Add(k); t.Add(k); t.Add(k - 1); t.Add(k + 1); } }
            line.Clear(); line.SetVertices(p); line.SetColors(c); line.SetTriangles(t, 0);
        }

        public void Gone() { Object.Destroy(root); Object.Destroy(rod); Object.Destroy(line); }
    }
}
