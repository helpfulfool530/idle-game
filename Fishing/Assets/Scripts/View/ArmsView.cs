using System.Collections.Generic;
using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;

namespace Fishing.View
{
    /// <summary>
    /// The player's own arms as they are drawn: the skin with the shapes of its flesh, the rolled sleeves, and the bones that <see cref="Arms"/> has put in their places.
    /// </summary>
    public sealed class ArmsView
    {
        /// <summary>What one arm is drawn from. "Held" is the skin as it lies around one fish.</summary>
        sealed class Kind { public Mesh Skin, Held, Sleeve; public Vector3[] Normals; }
        static readonly Kind[] kinds = new Kind[2]; static Material skin, shade, cloth, dark; static Arms.Model model; static readonly string[] wrist = { "down", "up", "rad", "uln" };

        public readonly Transform Root; public readonly Arms Arms; readonly Transform[][] joints = new Transform[2][]; readonly SkinnedMeshRenderer[] skins = new SkinnedMeshRenderer[2], sleeves = new SkinnedMeshRenderer[2]; readonly N3[][] made = new N3[2][]; readonly int[] shown = new int[4];

        /// <summary>The arm as Tools/art/arms built it.</summary>
        public static Arms.Model Model => model ??= new Arms.Model(Resources.Load<TextAsset>("People/arm").bytes);

        public ArmsView(int layer)
        {
            var m = Model; Arms = new Arms(m); Root = new GameObject("arms").transform; if (skin == null) { skin = Skin(); shade = Dark(skin); cloth = Art.Cloth(new Color(0.275f, 0.300f, 0.205f)); dark = Dark(cloth); }
            for (int s = 0; s < 2; s++)
            {
                var k = kinds[s] ??= Make(m, s); var j = joints[s] = new Transform[m.Bones.Length]; for (int i = 0; i < j.Length; i++) { j[i] = new GameObject(m.Bones[i].Name).transform; j[i].SetParent(Root, false); }
                SkinnedMeshRenderer Drawn(string name, Mesh mesh, Material mat) { var g = new GameObject(name) { layer = layer }; g.transform.SetParent(Root, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = j; r.rootBone = Root; r.sharedMaterial = mat; r.quality = SkinQuality.Bone4; r.localBounds = new Bounds(new Vector3(0, 1.3f, 0.3f), Vector3.one * 2.6f); r.skinnedMotionVectors = false; return r; }
                skins[s] = Drawn("skin", k.Skin, skin); skins[s].sharedMaterials = new[] { skin, shade }; sleeves[s] = Drawn("sleeve", k.Sleeve, cloth); sleeves[s].sharedMaterials = new[] { cloth, dark };
            }
            for (int i = 0; i < 4; i++) shown[i] = m.S(wrist[i]); Show();
        }

        public bool Seen { set { for (int s = 0; s < 2; s++) { if (skins[s].enabled != value) skins[s].enabled = value; if (sleeves[s].enabled != value) sleeves[s].enabled = value; } } }

        // From the world into the angler's space.
        public N3 In(Vector3 p) => RodView.N(Root.InverseTransformPoint(p)); public N3 Way(Vector3 v) => RodView.N(Root.InverseTransformDirection(v)); public NQ In(Quaternion q) { q = Quaternion.Inverse(Root.rotation) * q; return new NQ(q.x, q.y, q.z, q.w); }

        /// <summary>Gives the bones and the shapes to the skin. Comes after everything else in a frame.</summary>
        public void Show()
        {
            for (int s = 0; s < 2; s++)
            {
                var a = Arms.Both[s]; var j = joints[s]; for (int i = 0; i < j.Length; i++) { var q = a.Turn[i]; j[i].localPosition = RodView.U(a.At[i]); j[i].localRotation = new Quaternion(q.X, q.Y, q.Z, q.W); }
                if (a.Own != null)
                {
                    if (made[s] != a.Own) { made[s] = a.Own; Dress(s, a.Own); } if (skins[s].sharedMesh != kinds[s].Held) skins[s].sharedMesh = kinds[s].Held; for (int i = 0; i < 4; i++) skins[s].SetBlendShapeWeight(i, a.Shapes[shown[i]] * 100); continue;
                }
                if (skins[s].sharedMesh != kinds[s].Skin) skins[s].sharedMesh = kinds[s].Skin; for (int i = 0; i < a.Shapes.Length; i++) skins[s].SetBlendShapeWeight(i, a.Shapes[i] * 100);
            }
        }

        /// <summary>Splits a material in two: this one is seen and throws no shadow, and the other one only throws it.</summary>
        static Material Dark(Material m) { var d = new Material(m) { name = m.name + ", its shadow" }; m.SetShaderPassEnabled("ShadowCaster", false); d.SetShaderPassEnabled("UniversalForward", false); d.SetShaderPassEnabled("DepthOnly", false); return d; }

        static Vector3 Side(N3 v, int s) => new Vector3(s == 0 ? -v.X : v.X, v.Y, v.Z);

        /// <summary>Lays the skin around the fish that the hand holds.</summary>
        static void Dress(int s, N3[] own)
        {
            var m = Model; var p = new N3[m.Skin.Length]; for (int i = 0; i < p.Length; i++) p[i] = m.Skin[i] + own[i]; var n = Normals(m, p); var v = new Vector3[m.Same.Length]; var o = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) { v[i] = Side(p[m.Same[i]], s); o[i] = Side(n[m.Same[i]], s); } var held = kinds[s].Held; held.SetVertices(v); held.SetNormals(o); held.UploadMeshData(false);
        }

        static N3[] Normals(Arms.Model m, N3[] p)
        {
            var n = new N3[p.Length]; var q = m.Quads; for (int i = 0; i < q.Length; i += 4) { int a = m.Same[q[i]], b = m.Same[q[i + 1]], c = m.Same[q[i + 2]], d = m.Same[q[i + 3]]; var x = N3.Cross(p[c] - p[a], p[d] - p[b]); n[a] += x; n[b] += x; n[c] += x; n[d] += x; } for (int i = 0; i < n.Length; i++) n[i] = N3.Normalize(n[i]); return n;
        }

        /// <summary>The same skin in fewer triangles, on some of its own places, so that it moves with it: enough for a shadow, which would otherwise cost more than the arms themselves.</summary>
        static int[] Coarse(N3[] skin, byte[] of, byte[] share, System.Func<int, int> same, int count, int[] sides, float wide)
        {
            var cells = new Dictionary<(int, int, int, int), List<int>>(); var first = new int[skin.Length]; for (int i = count - 1; i >= 0; i--) first[same(i)] = i;
            for (int i = 0; i < skin.Length; i++) { var p = skin[i]; int b = 0; for (int k = 1; k < 4; k++) if (share[i * 4 + k] > share[i * 4 + b]) b = k; var key = (Mathf.FloorToInt(p.X / wide), Mathf.FloorToInt(p.Y / wide), Mathf.FloorToInt(p.Z / wide), (int)of[i * 4 + b]); if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<int>(); l.Add(i); }
            var to = new int[skin.Length]; foreach (var l in cells.Values) { var c = N3.Zero; foreach (int i in l) c += skin[i] / l.Count; int best = l[0]; foreach (int i in l) if (N3.DistanceSquared(skin[i], c) < N3.DistanceSquared(skin[best], c)) best = i; foreach (int i in l) to[i] = first[best]; }
            var t = new List<int>(); for (int i = 0; i < sides.Length; i += 3) { int a = to[same(sides[i])], b = to[same(sides[i + 1])], c = to[same(sides[i + 2])]; if (a != b && b != c && c != a) { t.Add(a); t.Add(b); t.Add(c); } } return t.ToArray();
        }

        static Kind Make(Arms.Model m, int s)
        {
            int V = m.Same.Length; BoneWeight[] Hung(byte[] of, byte[] share, int count, System.Func<int, int> same) { var w = new BoneWeight[count]; for (int i = 0; i < count; i++) { int k = same(i) * 4; w[i] = new BoneWeight { boneIndex0 = of[k], boneIndex1 = of[k + 1], boneIndex2 = of[k + 2], boneIndex3 = of[k + 3], weight0 = share[k] / 255f, weight1 = share[k + 1] / 255f, weight2 = share[k + 2] / 255f, weight3 = share[k + 3] / 255f }; } return w; }
            int[] Sides(int[] q) { var t = new int[q.Length / 4 * 6]; for (int i = 0, k = 0; i < q.Length; i += 4) { int a = q[i], b = q[i + 1], c = q[i + 2], d = q[i + 3]; if (s == 0) (b, d) = (d, b); t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = a; t[k++] = c; t[k++] = d; } return t; }
            var binds = new Matrix4x4[m.Bones.Length]; for (int i = 0; i < binds.Length; i++) binds[i] = Matrix4x4.Translate(-Side(m.Bones[i].Head, s)); var normal = Normals(m, m.Skin); var weights = Hung(m.Of, m.Share, V, i => m.Same[i]); var sides = Sides(m.Quads); var uv = new Vector2[V]; for (int i = 0; i < V; i++) uv[i] = new Vector2(m.Uv[i].X, m.Uv[i].Y);
            var rest = new Vector3[V]; var n0 = new Vector3[V]; for (int i = 0; i < V; i++) { rest[i] = Side(m.Skin[m.Same[i]], s); n0[i] = Side(normal[m.Same[i]], s); }
            var shade_ = Coarse(m.Skin, m.Of, m.Share, i => m.Same[i], V, sides, 0.005f);
            Mesh Bare(string name) { var mesh = new Mesh { name = name, indexFormat = V > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = rest, normals = n0, uv = uv, boneWeights = weights, bindposes = binds }; mesh.SetTriangles(sides, 0); mesh.RecalculateTangents(); mesh.subMeshCount = 2; mesh.SetTriangles(shade_, 1); return mesh; }
            var skin = Bare("arm"); var held = Bare("arm with fish"); held.MarkDynamic(); var add = new Vector3[m.Shapes.Length][]; var turn = new Vector3[m.Shapes.Length][];
            System.Threading.Tasks.Parallel.For(0, m.Shapes.Length, k => { var h = m.Shapes[k]; var p = (N3[])m.Skin.Clone(); for (int i = 0; i < h.Where.Length; i++) p[h.Where[i]] += h.Moved[i]; var n = Normals(m, p); var dv = add[k] = new Vector3[V]; var dn = turn[k] = new Vector3[V]; for (int i = 0; i < V; i++) { int j = m.Same[i]; dv[i] = Side(p[j] - m.Skin[j], s); dn[i] = Side(n[j] - normal[j], s); } });
            for (int k = 0; k < add.Length; k++) skin.AddBlendShapeFrame(m.Shapes[k].Name, 100, add[k], turn[k], null); foreach (var w in wrist) { int k = m.S(w); held.AddBlendShapeFrame(w, 100, add[k], turn[k], null); }
            var c = m.Sleeve; int C = c.Skin.Length; var at = new Vector3[C]; var o = new Vector3[C]; var u = new Vector2[C]; var shade = new Color[C]; for (int i = 0; i < C; i++) { at[i] = Side(c.Skin[i], s); o[i] = Side(c.Out[i], s); u[i] = new Vector2(c.Uv[i].X, c.Uv[i].Y); shade[i] = new Color(c.Shade[i], c.Shade[i], c.Shade[i] * 0.98f, 1); }
            var sleeve = new Mesh { name = "sleeve", vertices = at, normals = o, uv = u, colors = shade, boneWeights = Hung(c.Of, c.Share, C, i => i), bindposes = binds }; var folds = Sides(c.Quads); sleeve.SetTriangles(folds, 0); sleeve.RecalculateTangents(); sleeve.subMeshCount = 2; sleeve.SetTriangles(Coarse(c.Skin, c.Of, c.Share, i => i, C, folds, 0.008f), 1); sleeve.UploadMeshData(true); skin.UploadMeshData(true); return new Kind { Skin = skin, Held = held, Sleeve = sleeve };
        }

        static Material Skin()
        {
            Texture2D Picture(string name, bool slopes) { var file = Resources.Load<TextAsset>("People/" + name); if (file == null) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, slopes) { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; t.LoadImage(file.bytes); if (!slopes) t.Compress(true); t.Apply(false, true); return t; }
            var m = new Material(Art.Shader("Skin")) { name = "skin" }; var c = Picture("arm_colour", false); if (c != null) m.SetTexture("_MainTex", c); var b = Picture("arm_relief", true); if (b != null) m.SetTexture("_BumpMap", b); var w = Picture("arm_wet", true); if (w != null) m.SetTexture("_MaskTex", w); return m;
        }
    }
}
