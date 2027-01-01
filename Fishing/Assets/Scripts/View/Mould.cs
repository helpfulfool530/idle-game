using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fishing.View
{
    /// <summary>
    /// Moulds the body of an animal as one would in clay: rounded lumps of muscle and bone that melt into each other, each one
    /// hung on a bone. The skin around them is found when the game starts, and it bends where the bones do.
    /// </summary>
    public sealed class Mould
    {
        struct Lump { public Vector3 A, B; public float Ra, Rb, Flat, Soft; public int Bone; public bool Hole; }
        public struct Bone { public string Name; public Vector3 A, B, Up, Hair; }
        /// <summary>Colour with the length of the fur in alpha, and more: how wet and smooth, how open to the sky, how thin, what kind.</summary>
        public delegate void Painter(Vector3 at, Vector3 normal, int bone, ref Color c, ref Vector4 more);

        readonly List<Lump> lumps = new List<Lump>(); public readonly List<Bone> Bones = new List<Bone>(); public Painter Paint = (Vector3 a, Vector3 n, int b, ref Color c, ref Vector4 m) => { };
        readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(), rest = new List<Vector3>(); readonly List<Vector4> flow = new List<Vector4>(), more = new List<Vector4>(); readonly List<Color> col = new List<Color>(); readonly List<BoneWeight> weights = new List<BoneWeight>(); readonly List<int> tris = new List<int>();
        public int Triangles => tris.Count / 3;

        /// <param name="hair">Which way the hair lies along this bone: 1 from A to B, -1 back.</param>
        public int Joint(string name, Vector3 a, Vector3 b, Vector3 up, float hair = 1) { Bones.Add(new Bone { Name = name, A = a, B = b, Up = up, Hair = (b - a).normalized * hair }); return Bones.Count - 1; }

        /// <summary>One lump from a to b. Flat below 1 makes it narrower from side to side than it is deep; soft is how far it melts into the others.</summary>
        public void Add(int bone, Vector3 a, Vector3 b, float ra, float rb, float flat = 1, float soft = 0.03f, bool hole = false) => lumps.Add(new Lump { A = a, B = b, Ra = ra, Rb = rb, Flat = flat, Soft = soft, Bone = bone, Hole = hole });
        /// <summary>The same on both sides; bones come as the left one and the next, the right one.</summary>
        public void Pair(int left, int right, Vector3 a, Vector3 b, float ra, float rb, float flat = 1, float soft = 0.03f, bool hole = false) { Add(right, a, b, ra, rb, flat, soft, hole); Add(left, Other(a), Other(b), ra, rb, flat, soft, hole); }
        public static Vector3 Other(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        static float Far(in Lump l, Vector3 q)
        {
            if (l.Flat != 1) { float mid = l.A.x, along = l.B.x - l.A.x; float t = Mathf.Clamp01(Vector3.Dot(q - l.A, l.B - l.A) / Mathf.Max(1e-6f, (l.B - l.A).sqrMagnitude)); mid += along * t; q.x = mid + (q.x - mid) / l.Flat; }
            Vector3 ba = l.B - l.A, pa = q - l.A; float l2 = Vector3.Dot(ba, ba), rr = l.Ra - l.Rb, a2 = l2 - rr * rr; float d; if (l2 < 1e-8f || a2 <= 1e-9f) d = pa.magnitude - Mathf.Max(l.Ra, l.Rb);
            else
            {
                float il2 = 1 / l2, y = Vector3.Dot(pa, ba), z = y - l2, x2 = (pa * l2 - ba * y).sqrMagnitude, y2 = y * y * l2, z2 = z * z * l2, k = Mathf.Sign(rr) * rr * rr * x2;
                if (Mathf.Sign(z) * a2 * z2 > k) d = Mathf.Sqrt(x2 + z2) * il2 - l.Rb; else if (Mathf.Sign(y) * a2 * y2 < k) d = Mathf.Sqrt(x2 + y2) * il2 - l.Ra; else d = (Mathf.Sqrt(x2 * a2 * il2) + y * rr) * il2 - l.Ra;
            }
            return d * Mathf.Min(1, l.Flat);
        }

        /// <summary>Where the skin is, from a place inside on in this direction: for an eye, which must lie in it and not below it.</summary>
        public Vector3 Skin(Vector3 from, Vector3 way) { var all = new int[lumps.Count]; for (int i = 0; i < all.Length; i++) all[i] = i; way = way.normalized; float far = 0; for (int k = 0; k < 60; k++) far += Mathf.Max(0.0002f, -Field(from + way * far, all, all.Length) * 0.7f) * (Field(from + way * far, all, all.Length) < 0 ? 1 : 0); return from + way * far; }

        float Field(Vector3 q, int[] some, int count)
        {
            float d = 1e3f; for (int i = 0; i < count; i++) { var l = lumps[some[i]]; float e = Far(l, q); if (l.Hole) { float g = Mathf.Max(l.Soft - Mathf.Abs(-d - e), 0) / l.Soft; d = -(Mathf.Min(-d, e) - g * g * l.Soft * 0.25f); continue; } float h = Mathf.Max(l.Soft - Mathf.Abs(d - e), 0) / l.Soft; d = Mathf.Min(d, e) - h * h * l.Soft * 0.25f; }
            return d;
        }

        /// <summary>Finds the skin inside a box, in steps of so many metres.</summary>
        public void Cast(Vector3 min, Vector3 max, float step)
        {
            const int B = 8; int nx = Mathf.CeilToInt((max.x - min.x) / step / B) * B + 1, ny = Mathf.CeilToInt((max.y - min.y) / step / B) * B + 1, nz = Mathf.CeilToInt((max.z - min.z) / step / B) * B + 1; var d = new float[nx * ny * nz]; for (int i = 0; i < d.Length; i++) d[i] = float.NaN;
            int At(int x, int y, int z) => (z * ny + y) * nx + x; Vector3 P(int x, int y, int z) => min + new Vector3(x, y, z) * step; var every = new int[lumps.Count]; for (int i = 0; i < every.Length; i++) every[i] = i;
            var cells = new Dictionary<int, int>(); var owner = new List<int[]>(); var spots = new List<Vector3>(); float half = B * step * 0.8661f; var full = new List<(int, int, int, int[])>();
            for (int bz = 0; bz < nz - 1; bz += B) for (int by = 0; by < ny - 1; by += B) for (int bx = 0; bx < nx - 1; bx += B)
            {
                var mid = P(bx, by, bz) + Vector3.one * (B * step * 0.5f); float f = Field(mid, every, every.Length); if (Mathf.Abs(f) > half * 1.02f) { for (int z = 0; z <= B; z++) for (int y = 0; y <= B; y++) for (int x = 0; x <= B; x++) { int k = At(bx + x, by + y, bz + z); if (float.IsNaN(d[k])) d[k] = f; } continue; }
                // Only the lumps that can matter here.
                float least = 1e9f; var far = new float[lumps.Count]; for (int i = 0; i < far.Length; i++) { far[i] = Far(lumps[i], mid); if (!lumps[i].Hole) least = Mathf.Min(least, far[i]); } var near = new List<int>(); for (int i = 0; i < far.Length; i++) if (far[i] < Mathf.Max(least, 0) + 2.4f * half + lumps[i].Soft * 1.5f) near.Add(i);
                full.Add((bx, by, bz, near.ToArray()));
            }
            foreach (var (bx, by, bz, some) in full) for (int z = 0; z <= B; z++) for (int y = 0; y <= B; y++) for (int x = 0; x <= B; x++) d[At(bx + x, by + y, bz + z)] = Field(P(bx + x, by + y, bz + z), some, some.Length);
            foreach (var (bx, by, bz, some) in full) for (int z = bz; z < bz + B; z++) for (int y = by; y < by + B; y++) for (int x = bx; x < bx + B; x++)
            {
                int inside = 0; for (int c = 0; c < 8; c++) if (d[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))] < 0) inside++; if (inside == 0 || inside == 8) continue; var sum = Vector3.zero; int cuts = 0;
                for (int c = 0; c < 8; c++) for (int a = 0; a < 3; a++) { if ((c >> a & 1) != 0) continue; int e = c | 1 << a; float u = d[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))], v = d[At(x + (e & 1), y + (e >> 1 & 1), z + (e >> 2))]; if (u < 0 == v < 0) continue; sum += Vector3.Lerp(P(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2)), P(x + (e & 1), y + (e >> 1 & 1), z + (e >> 2)), u / (u - v)); cuts++; }
                cells[At(x, y, z)] = spots.Count; spots.Add(sum / cuts); owner.Add(some);
            }
            int first = p.Count, m = spots.Count; var pp = new Vector3[m]; var nn = new Vector3[m]; var ff = new Vector4[m]; var mm = new Vector4[m]; var cc = new Color[m]; var ww = new BoneWeight[m];
            Parallel.For(0, m, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                var q = spots[i]; var some = owner[i]; Vector3 g = Vector3.up; for (int k = 0; k < 4; k++) { float f = Field(q, some, some.Length); g = Slope(q, some); if (k < 3) q -= Vector3.ClampMagnitude(g * (f / Mathf.Max(0.2f, g.sqrMagnitude)), step * 0.7f); }
                g = g.normalized; float open = 0; foreach (float s in new[] { 0.02f, 0.05f, 0.11f }) open += Mathf.Clamp01(Field(q + g * s, every, every.Length) / s) / 3; pp[i] = q; nn[i] = g; ww[i] = Weigh(q, out int bone, out var hair); hair -= g * Vector3.Dot(hair, g); ff[i] = hair.normalized; ff[i].w = 1; var c = Color.gray; var mo = new Vector4(0, Mathf.Lerp(0.35f, 1, open), 0, 0); Paint(q, g, bone, ref c, ref mo); cc[i] = c; mm[i] = mo;
            });
            p.AddRange(pp); n.AddRange(nn); rest.AddRange(pp); flow.AddRange(ff); more.AddRange(mm); col.AddRange(cc); weights.AddRange(ww);
            foreach (var kv in cells)
            {
                int k = kv.Key, x = k % nx, y = k / nx % ny, z = k / nx / ny; bool here = d[k] < 0;
                for (int a = 0; a < 3; a++)
                {
                    int x1 = x + (a == 0 ? 1 : 0), y1 = y + (a == 1 ? 1 : 0), z1 = z + (a == 2 ? 1 : 0); if (x1 >= nx || y1 >= ny || z1 >= nz || d[At(x1, y1, z1)] < 0 == here) continue; int ux = a == 0 ? 0 : 1, uy = a == 0 ? 1 : 0, vy = a == 2 ? 1 : 0, vz = a == 2 ? 0 : 1; if (x - ux < 0 || y - uy - vy < 0 || z - vz < 0) continue;
                    if (!cells.TryGetValue(At(x - ux, y - uy, z), out int q1) || !cells.TryGetValue(At(x - ux, y - uy - vy, z - vz), out int q2) || !cells.TryGetValue(At(x, y - vy, z - vz), out int q3)) continue; Face(first + kv.Value, first + q1, first + q2, first + q3);
                }
            }
        }

        void Face(int a, int b, int c, int d)
        {
            bool turn = Vector3.Dot(Vector3.Cross(p[c] - p[a], p[d] - p[b]), n[a] + n[b] + n[c] + n[d]) < 0; if (turn) { int t = b; b = d; d = t; }
            if ((p[a] - p[c]).sqrMagnitude < (p[b] - p[d]).sqrMagnitude) tris.AddRange(new[] { a, b, c, a, c, d }); else tris.AddRange(new[] { a, b, d, b, c, d });
        }

        Vector3 Slope(Vector3 q, int[] some)
        {
            const float e = 0.0015f; Vector3 a = new Vector3(1, -1, -1), b = new Vector3(-1, -1, 1), c = new Vector3(-1, 1, -1), d = Vector3.one; int k = some.Length;
            return (a * Field(q + a * e, some, k) + b * Field(q + b * e, some, k) + c * Field(q + c * e, some, k) + d * Field(q + d * e, some, k)) / (4 * e);
        }

        /// <summary>Which bones move this piece of skin: those of the nearest lumps.</summary>
        BoneWeight Weigh(Vector3 q, out int main, out Vector3 hair)
        {
            var w = new float[Bones.Count]; float least = 1e9f; foreach (var l in lumps) if (!l.Hole) least = Mathf.Min(least, Far(l, q)); foreach (var l in lumps) { if (l.Hole) continue; float s = Mathf.Clamp((l.Ra + l.Rb) * 0.16f, 0.003f, 0.028f), f = (Far(l, q) - least) / s; if (f < 9) w[l.Bone] = Mathf.Max(w[l.Bone], Mathf.Exp(-f)); }
            var o = new BoneWeight(); float all = 0; main = 0; hair = Vector3.zero; var pick = new int[4]; var size = new float[4]; for (int k = 0; k < 4; k++) { int best = 0; for (int i = 1; i < w.Length; i++) if (w[i] > w[best]) best = i; pick[k] = best; size[k] = w[best]; all += w[best]; hair += Bones[best].Hair * w[best]; w[best] = 0; } main = pick[0];
            o.boneIndex0 = pick[0]; o.weight0 = size[0] / all; o.boneIndex1 = pick[1]; o.weight1 = size[1] / all; o.boneIndex2 = pick[2]; o.weight2 = size[2] / all; o.boneIndex3 = pick[3]; o.weight3 = size[3] / all; return o;
        }

        // ---- things that are not clay ----

        public int Point(Vector3 at, Vector3 normal, Vector3 hair, Color c, Vector4 what, int bone) { p.Add(at); rest.Add(at); n.Add(normal.normalized); flow.Add(new Vector4(hair.x, hair.y, hair.z, 1)); col.Add(c); more.Add(what); weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1 }); return p.Count - 1; }
        public void Tri(int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), n[a] + n[b] + n[c]) < 0) { int t = b; b = c; c = t; } tris.Add(a); tris.Add(b); tris.Add(c); }

        public void Ball(int bone, Vector3 mid, float radius, Color c, Vector4 what, int fine = 12)
        {
            int first = p.Count; for (int j = 0; j <= fine; j++) for (int i = 0; i <= fine; i++) { float a = i * 6.2832f / fine, b = Mathf.PI * j / fine; var v = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); Point(mid + v * radius, v, Vector3.down, c, what, bone); }
            for (int j = 0; j < fine; j++) for (int i = 0; i < fine; i++) { int k = first + j * (fine + 1) + i; Tri(k, k + 1, k + fine + 2); Tri(k, k + fine + 2, k + fine + 1); }
        }

        /// <summary>A round thing along a path: a claw, a toe, an antler.</summary>
        public void Horn(int bone, IList<Vector3> path, IList<float> radius, Func<float, Color> colour, Vector4 what, int sides = 7)
        {
            int first = p.Count; var up = Vector3.up; for (int j = 0; j < path.Count; j++)
            {
                var way = (path[Mathf.Min(j + 1, path.Count - 1)] - path[Mathf.Max(j - 1, 0)]).normalized; var x = Vector3.Cross(Mathf.Abs(way.y) > 0.9f ? Vector3.forward : up, way).normalized; var y = Vector3.Cross(way, x); for (int i = 0; i <= sides; i++) { float a = i * 6.2832f / sides; var v = x * Mathf.Cos(a) + y * Mathf.Sin(a); Point(path[j] + v * radius[j], v, way, colour(j / (path.Count - 1f)), what, bone); }
            }
            for (int j = 0; j < path.Count - 1; j++) for (int i = 0; i < sides; i++) { int k = first + j * (sides + 1) + i; Tri(k, k + 1, k + sides + 2); Tri(k, k + sides + 2, k + sides + 1); }
        }

        /// <summary>A feather from its root on: a little hollow, bowed down toward its tip. With a kind it gets its bars from the shader (0 of the hand, 1 of the arm, 2 of the tail), without one it is plain.</summary>
        /// <param name="slim">How much narrower it is near its end: the fingers of the hand.</param>
        public void Feather(int bone, Vector3 root, Vector3 way, Vector3 up, float tall, float wide, Color c, int kind = -1, float slim = 0, float bow = 0.05f)
        {
            way = way.normalized; var side = Vector3.Cross(up, way).normalized; up = Vector3.Cross(way, side); int first = p.Count; const int rows = 9;
            for (int j = 0; j <= rows; j++)
            {
                float t = j < rows - 2 ? j / (float)(rows - 2) * 0.86f : j == rows - 2 ? 0.86f : j == rows - 1 ? 0.955f : 1, w = wide * Mathf.Lerp(0.45f, 1, M(t / 0.22f)) * (1 - slim * M((t - 0.38f) / 0.22f)) * (t > 0.86f ? Mathf.Sqrt(Mathf.Max(0.02f, 1 - (t - 0.86f) * (t - 0.86f) / 0.0196f)) : 1);
                for (int i = -1; i <= 1; i++) { int k = Point(root + way * (tall * t) + side * (i * w) - up * (Mathf.Abs(i) * w * 0.14f + bow * tall * t * t), up + side * (i * 0.25f) + way * (bow * 2 * t), way, c, new Vector4(0, 1, 0.5f, kind < 0 ? 0 : 1), bone); if (kind >= 0) rest[k] = new Vector3(i, t, kind); }
            }
            for (int j = 0; j < rows; j++) for (int i = 0; i < 2; i++) { int k = first + j * 3 + i; Tri(k, k + 1, k + 4); Tri(k, k + 4, k + 3); }
        }
        static float M(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));

        /// <summary>Lets a second bone move this point, too.</summary>
        public void Share(int point, int other, float much) { var w = weights[point]; w.boneIndex1 = other; w.weight1 = much; w.weight0 = 1 - much; weights[point] = w; }

        public Mesh Make(string name)
        {
            var m = new Mesh { name = name, indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(p); m.SetNormals(n); m.SetTangents(flow); m.SetColors(col); m.SetUVs(0, rest); m.SetUVs(1, more); m.SetUVs(2, flow.ConvertAll(f => (Vector3)f)); m.SetTriangles(tris, 0); m.boneWeights = weights.ToArray(); m.bindposes = Bones.ConvertAll(b => Matrix4x4.TRS(b.A, Turn(b.B - b.A, b.Up), Vector3.one).inverse).ToArray(); m.RecalculateBounds(); return m;
        }

        public static Quaternion Turn(Vector3 way, Vector3 up) => Quaternion.LookRotation(way, up);
    }

    /// <summary>A moulded body in the world, whose bones can be put anywhere.</summary>
    public sealed class Body
    {
        public readonly GameObject Thing; public readonly Transform At; readonly Transform[] bones; readonly List<Mould.Bone> rest; readonly SkinnedMeshRenderer skin; readonly Material[] bare, furry; static readonly int shell = Shader.PropertyToID("_Shell"), gone = Shader.PropertyToID("_Gone"), wet = Shader.PropertyToID("_Wet"), fur = Shader.PropertyToID("_Fur");

        public Body(string name, Mould m, float hair, int shells)
        {
            Thing = new GameObject(name); At = Thing.transform; rest = m.Bones; bones = new Transform[rest.Count]; for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject(rest[i].Name).transform; bones[i].SetParent(At, false); bones[i].localPosition = rest[i].A; bones[i].localRotation = Mould.Turn(rest[i].B - rest[i].A, rest[i].Up); }
            skin = Thing.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = m.Make(name); skin.bones = bones; skin.rootBone = At; skin.localBounds = new Bounds(Vector3.up * 0.3f, Vector3.one * 3.4f); skin.quality = SkinQuality.Bone4; skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off; skin.skinnedMotionVectors = false;
            furry = new Material[shells + 1]; for (int i = 0; i <= shells; i++) { furry[i] = Wildlife.Coat(); furry[i].SetFloat(shell, i / (float)Mathf.Max(1, shells)); furry[i].SetFloat(fur, hair); if (i > 0) { furry[i].SetShaderPassEnabled("ShadowCaster", false); furry[i].SetShaderPassEnabled("DepthOnly", false); } } bare = new[] { furry[0] }; skin.sharedMaterials = bare; Thing.SetActive(false);
        }

        /// <summary>Puts a bone from a to b, in the body's own space.</summary>
        public void Set(int bone, Vector3 a, Vector3 b, Vector3 up) { bones[bone].localPosition = a; bones[bone].localRotation = Mould.Turn(b - a, up); }
        public Vector3 Rest(int bone) => rest[bone].A; public Vector3 End(int bone) => rest[bone].B; public Transform this[int bone] => bones[bone];

        /// <summary>Drawn before its first visit, smaller than a grain of sand, so that the picture does not stand still when the animal appears.</summary>
        public void Rehearse(Camera eye) { if (Thing.activeSelf) return; Thing.SetActive(true); At.position = eye.transform.position + eye.transform.forward * 2; Dress(eye, 0, 0); At.localScale = Vector3.one * 0.0005f; }

        bool full;
        /// <param name="missing">0 there, 1 not there: in between, grain by grain.</param>
        public void Dress(Camera eye, float missing, float damp)
        {
            At.localScale = Vector3.one; bool near = furry.Length > 1 && Vector3.Distance(eye.transform.position, At.position) < 24 * Walker.Wide / eye.fieldOfView; if (near != full) { full = near; skin.sharedMaterials = near ? furry : bare; } foreach (var m in near ? furry : bare) { m.SetFloat(gone, missing); m.SetFloat(wet, damp); }
        }
    }
}
