using System;
using System.Collections.Generic;
using System.Linq;
using Fishing.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Fishing.View
{
    /// <summary>
    /// A human being out of Resources/People (made by Tools/art/person.py): the skin, the clothes, and the bones that <see cref="Bones"/> bends.
    /// Places given to it are places in the world.
    /// </summary>
    public sealed class Person
    {
        [Serializable] sealed class Bone { public string name; public int parent; public float[] head, tail; }
        [Serializable] sealed class Part { public string name, kind, picture, bump; public int first, count; }
        [Serializable] sealed class Text { public Bone[] bones; public Part[] parts; public int vertices, points; }
        sealed class Model { public Text Text; public Mesh Mesh; public Material[] Skins; }

        /// <summary>The anglers in the order of their seats at the lake.</summary>
        public static readonly string[] Folk = { "tom", "ann", "ray", "mei" };
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>(); static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();

        public readonly Transform Root; public readonly Bones Bones; readonly Transform[] joints; readonly SkinnedMeshRenderer body;

        /// <summary>Unpacks somebody before the game begins, so that nobody's coming is seen as a halt.</summary>
        public static void Ready(string name) => Built(Find(name).Text.bones).Ready();

        public Person(string name, Transform parent = null)
        {
            var m = Find(name); var bones = m.Text.bones; int n = bones.Length; Bones = Built(bones); Root = new GameObject(name).transform; Root.SetParent(parent, false); joints = new Transform[n];
            // Every joint hangs on the root itself, because Bones already knows where each of them is.
            for (int i = 0; i < n; i++) { joints[i] = new GameObject(bones[i].name).transform; joints[i].SetParent(Root, false); joints[i].localPosition = RodView.U(Bones.Head[i]); }
            var g = new GameObject("body"); g.transform.SetParent(Root, false); body = g.AddComponent<SkinnedMeshRenderer>(); body.sharedMesh = m.Mesh; body.bones = joints; body.rootBone = Root; body.sharedMaterials = m.Skins; body.quality = SkinQuality.Bone4; body.localBounds = new Bounds(new Vector3(0, 1, 0.2f), new Vector3(2.6f, 2.8f, 2.6f));
        }

        static Bones Built(Bone[] all) { N3 At(float[] p) => new N3(p[0], p[1], p[2]); return new Bones(all.Select(b => b.name).ToArray(), all.Select(b => b.parent).ToArray(), all.Select(b => At(b.head)).ToArray(), all.Select(b => At(b.tail)).ToArray()); }

        public void Layer(int layer) { body.gameObject.layer = layer; }
        public void Shadows(bool on) { body.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
        public bool Seen { set { if (body.enabled != value) body.enabled = value; } }

        // From the world into the person's own space and back.
        public N3 In(Vector3 p) => RodView.N(Root.InverseTransformPoint(p)); public N3 Way(Vector3 v) => RodView.N(Root.InverseTransformDirection(v)); public Vector3 Out(N3 p) => Root.TransformPoint(RodView.U(p));

        /// <summary>A place beside the hips, right, up and ahead in metres, that leans with the back.</summary>
        public Vector3 FromHips(float x, float y, float z) { int spine = Bones.Of("spine03"); var hips = Bones.At[Bones.Of("spine05")]; return Out(hips + N3.Transform(new N3(x, y, z), Bones.Turn[spine])); }

        public void Rod(Vector3 seat, Vector3 axis, Vector3 up) => Bones.Rod(In(seat), Way(axis), Way(up));
        public void Crank(Vector3 knob, Vector3 axis, Vector3 up) => Bones.Crank(In(knob), Way(axis), Way(up));
        public void Fore(Vector3 place, Vector3 axis, Vector3 up) => Bones.Fore(In(place), Way(axis), Way(up));

        /// <summary>Holds a fish whose middle is here, whose head points "ahead" and whose back points "back".</summary>
        public void Carry(string kind, Vector3 middle, Vector3 ahead, Vector3 back, float metres, float plump = 1, bool shown = false)
        {
            var f = FishPicture.Find(kind); Bones.Carry(In(middle), Way(ahead), Way(back), metres, t => f != null ? f.Girth(t, plump) : (-0.32f + 0.80f * t, 0, 0.05f + 0.07f * Mathf.Sin(t * 2.4f), 0.02f + 0.04f * Mathf.Sin(t * 2.4f)), shown);
        }

        bool[] gone; int neck;
        /// <summary>Draws in all that is above the belly, for the angler's own body, of which one sees the legs: the eyes are where the head would be, and the arms are drawn by themselves.</summary>
        public void Headless() { gone = new bool[joints.Length]; neck = Bones.Of("spine04"); for (int i = 0; i < gone.Length; i++) { string n = joints[i].name; int p = Bones.Parent[i]; gone[i] = p >= 0 && gone[p] || n == "spine03"; if (gone[i]) joints[i].localScale = Vector3.zero; } }

        /// <summary>Gives the bones to the body. Comes after everything else in a frame.</summary>
        public void Show() { for (int i = 0; i < joints.Length; i++) { if (gone != null && gone[i]) { joints[i].localPosition = RodView.U(Bones.At[neck] + N3.Transform(new N3(0, 0.09f, -0.05f), Bones.Turn[neck])); continue; } var q = Bones.Turn[i]; joints[i].localPosition = RodView.U(Bones.At[i]); joints[i].localRotation = new Quaternion(q.X, q.Y, q.Z, q.W); } }

        static Model Find(string name)
        {
            if (models.TryGetValue(name, out var m)) return m; var b = Resources.Load<TextAsset>("People/" + name).bytes; int n = BitConverter.ToInt32(b, 4), at = 8 + n; var text = JsonUtility.FromJson<Text>(System.Text.Encoding.UTF8.GetString(b, 8, n)); int v = text.vertices;
            var p = new Vector3[v]; var normal = new Vector3[v]; var uv = new Vector2[v]; var w = new BoneWeight[v]; float F(int i) => BitConverter.ToSingle(b, i);
            for (int i = 0; i < v; i++, at += 12) p[i] = new Vector3(F(at), F(at + 4), F(at + 8)); for (int i = 0; i < v; i++, at += 4) normal[i] = new Vector3((sbyte)b[at] / 127f, (sbyte)b[at + 1] / 127f, (sbyte)b[at + 2] / 127f).normalized; for (int i = 0; i < v; i++, at += 8) uv[i] = new Vector2(F(at), F(at + 4));
            for (int i = 0; i < v; i++) { int q = at + i * 4, s = at + v * 4 + i * 4; w[i] = new BoneWeight { boneIndex0 = b[q], boneIndex1 = b[q + 1], boneIndex2 = b[q + 2], boneIndex3 = b[q + 3], weight0 = b[s] / 255f, weight1 = b[s + 1] / 255f, weight2 = b[s + 2] / 255f, weight3 = b[s + 3] / 255f }; } at += v * 8;
            if (name == "arms") return models[name] = Sleeved(text, p, normal, uv, w, b, at);
            var mesh = new Mesh { name = name, indexFormat = v > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = p, normals = normal, uv = uv, boneWeights = w }; var binds = new Matrix4x4[text.bones.Length]; for (int i = 0; i < binds.Length; i++) { var h = text.bones[i].head; binds[i] = Matrix4x4.Translate(new Vector3(-h[0], -h[1], -h[2])); } mesh.bindposes = binds; mesh.subMeshCount = text.parts.Length; m = new Model { Text = text, Mesh = mesh, Skins = new Material[text.parts.Length] };
            for (int k = 0; k < text.parts.Length; k++) { var part = text.parts[k]; var t = new int[part.count]; for (int i = 0; i < t.Length; i++) t[i] = BitConverter.ToInt32(b, at + (part.first + i) * 4); mesh.SetTriangles(t, k, false); m.Skins[k] = Skin(part); }
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.UploadMeshData(false); return models[name] = m;
        }

        /// <summary>
        /// The player's own arms are always near the eye, too near for the jacket that everybody else wears. They keep their
        /// skin and get sleeves of their own: fine rings around the arm, with folds at the elbow, a cuff and its hem.
        /// </summary>
        static Model Sleeved(Text text, Vector3[] p, Vector3[] normal, Vector2[] uv, BoneWeight[] w, byte[] b, int at)
        {
            var parts = text.parts.Where(q => q.kind != "cloth").ToArray(); var P = new List<Vector3>(p); var N = new List<Vector3>(normal); var U = new List<Vector2>(uv); var near = new bool[p.Length];
            // The hands have a finer picture of their own (Tools/art/hands.py), made for the right one; the left one wears it mirrored.
            for (int i = 0; i < uv.Length; i++) { var q = uv[i]; if (q.x > 0.565f) q.x = 1.12439f - q.x; if (near[i] = q.x > 0.358f && q.x < 0.558f && q.y > 0.008f && q.y < 0.200f) U[i] = new Vector2((q.x - 0.358f) / 0.200f, (q.y - 0.008f) / 0.192f); }
            var W = new List<BoneWeight>(w); var C = new List<Color>(); for (int i = 0; i < p.Length; i++) C.Add(Color.white); var T = new List<int>();
            foreach (string hand in new[] { "L", "R" })
            {
                int Joint(string n) => Array.FindIndex(text.bones, q => q.name == n + "." + hand); Vector3 Head(int i) => new Vector3(text.bones[i].head[0], text.bones[i].head[1], text.bones[i].head[2]);
                int up1 = Joint("upperarm01"), up2 = Joint("upperarm02"), low1 = Joint("lowerarm01"), low2 = Joint("lowerarm02"), wrist = Joint("wrist"); Vector3 elbow = Head(low1), shoulder = Head(up1) + (Head(up1) - elbow).normalized * 0.22f, end = Vector3.Lerp(elbow, Head(wrist), 0.80f); float upper = Vector3.Distance(shoulder, elbow), lower = Vector3.Distance(elbow, end), whole = upper + lower;
                Vector3 Way(float s) { Vector3 On(float q) => q < upper ? Vector3.Lerp(shoulder, elbow, q / upper) : Vector3.Lerp(elbow, end, (q - upper) / lower); const float soft = 0.055f; return (On(s - soft) + 2 * On(s) + On(s + soft)) / 4; }
                const int rings = 108, around = 44; int first = P.Count, row = around + 1; var u = Vector3.Cross(elbow - shoulder, Vector3.forward).normalized; float seed = hand == "L" ? 3 : 41;
                for (int i = 0; i <= rings + 5; i++)
                {
                    // Past the last ring the cloth turns in under itself, which gives the hem its thickness.
                    int k = Mathf.Min(i, rings); float s = whole * k / rings, inside = Mathf.Max(0, i - rings); var c = Way(s) ; var dir = (Way(Mathf.Min(whole, s + 0.004f)) - Way(Mathf.Max(0, s - 0.004f))).normalized; if (inside > 1) c -= dir * (0.008f * (inside - 1)); u = (u - dir * Vector3.Dot(u, dir)).normalized; var v = Vector3.Cross(dir, u);
                    float left = whole - s, cuff = M.Smooth(0.058f, 0.054f, left), radius = Mathf.Lerp(0.074f, 0.058f, M.Smooth(upper * 0.4f, upper * 1.05f, s)); radius = Mathf.Lerp(radius, 0.0385f, M.Smooth(upper * 0.9f, whole - 0.05f, s)) + 0.0020f * cuff - 0.0010f * Mathf.Exp(-Mathf.Pow((left - 0.057f) / 0.0025f, 2)) - 0.0012f * Mathf.Exp(-Mathf.Pow((left - 0.009f) / 0.0012f, 2));
                    float bend = Mathf.Exp(-Mathf.Pow((s - upper) / 0.075f, 2)), gather = Mathf.Exp(-Mathf.Pow((left - 0.095f) / 0.035f, 2)), slack = (1 - cuff) * (0.0025f + 0.0060f * bend + 0.0045f * gather); BoneWeight bones = Bones4(s);
                    for (int j = 0; j <= around; j++)
                    {
                        float a = j * Mathf.PI * 2 / around, x = Mathf.Cos(a), y = Mathf.Sin(a); float fold = 1 - Mathf.Abs(2 * M.Fractal(x * 1.1f + seed + s * 9, y * 1.1f + 20 + s * 26, 3) - 1) * 2.2f, broad = M.Fractal(x * 0.8f + 60 + seed, y * 0.8f + s * 7 + 9, 2) - 0.5f; float r = radius + slack * fold + 0.004f * broad * (1 - cuff) - (inside > 0 ? 0.0014f + 0.0006f * inside : 0);
                        var o = u * x + v * y; P.Add(c + o * r); N.Add(o); U.Add(new Vector2(j * 8f / around, s / 0.045f)); W.Add(bones); float shade = inside > 1 ? 0.35f : (0.80f + 0.30f * Mathf.Clamp01(0.5f + fold * 0.5f * (1 - cuff))) * (1 - 0.45f * Mathf.Exp(-Mathf.Pow((left - 0.057f) / 0.0018f, 2)) - 0.30f * Mathf.Exp(-Mathf.Pow((left - 0.009f) / 0.0009f, 2))); C.Add(new Color(shade, shade, shade * 0.97f, 1));
                    }
                }
                for (int i = 0; i < rings + 5; i++) for (int j = 0; j < around; j++) { int a = first + i * row + j; T.Add(a); T.Add(a + 1); T.Add(a + row); T.Add(a + 1); T.Add(a + row + 1); T.Add(a + row); }
                for (int i = 0; i <= rings + 5; i++) for (int j = 0; j <= around; j++) { int jn = j == around ? 1 : j + 1, jp = j == 0 ? around - 1 : j - 1; var along = P[first + Mathf.Min(rings + 5, i + 1) * row + j] - P[first + Mathf.Max(0, i - 1) * row + j]; var over = P[first + i * row + jn] - P[first + i * row + jp]; var n = Vector3.Cross(along, over).normalized; int me = first + i * row + j; if (i <= rings && Vector3.Dot(n, N[me]) < 0) n = -n; if (n.sqrMagnitude > 0.5f) N[me] = n; }
                BoneWeight Bones4(float s)
                {
                    float past = M.Smooth(upper - 0.055f, upper + 0.055f, s), far = M.Smooth(upper + lower * 0.35f, upper + lower * 0.80f, s), begin = M.Smooth(upper * 0.72f, upper * 0.52f, s); return new BoneWeight { boneIndex0 = up2, weight0 = (1 - past) * (1 - begin), boneIndex1 = low1, weight1 = past * (1 - far), boneIndex2 = low2, weight2 = past * far, boneIndex3 = up1, weight3 = (1 - past) * begin };
                }
            }
            var mesh = new Mesh { name = "arms", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 }; mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.SetColors(C); mesh.boneWeights = W.ToArray(); mesh.bindposes = text.bones.Select(q => Matrix4x4.Translate(new Vector3(-q.head[0], -q.head[1], -q.head[2]))).ToArray(); mesh.subMeshCount = parts.Length + 2; var made = new Material[parts.Length + 2]; var hands = new List<int>();
            for (int k = 0; k < parts.Length; k++) { var t = new int[parts[k].count]; for (int i = 0; i < t.Length; i++) t[i] = BitConverter.ToInt32(b, at + (parts[k].first + i) * 4); var rest = new List<int>(); for (int i = 0; i < t.Length; i += 3) { var to = parts[k].kind == "skin" && near[t[i]] && near[t[i + 1]] && near[t[i + 2]] ? hands : rest; to.Add(t[i]); to.Add(t[i + 1]); to.Add(t[i + 2]); } mesh.SetTriangles(rest, k, false); made[k] = Skin(parts[k]); }
            mesh.SetTriangles(T, parts.Length, false); made[parts.Length] = Art.Cloth(new Color(0.275f, 0.300f, 0.205f)); mesh.SetTriangles(hands, parts.Length + 1, false);
            var bare = made[parts.Length + 1] = Art.Thing(Picture("hand_tom", false), Picture("hand_bump", true), 1); bare.name = "hands"; bare.SetTexture("_MaskTex", Picture("hand_wet", true)); bare.SetFloat("_Vary", 0); bare.SetColor("_Tint", new Color(0.86f, 0.78f, 0.74f)); mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.UploadMeshData(false); return new Model { Text = text, Mesh = mesh, Skins = made };
        }

        static Material Skin(Part part)
        {
            string key = part.picture + " " + part.kind; if (skins.TryGetValue(key, out var m)) return m; m = Art.Thing(Picture(part.picture, false), string.IsNullOrEmpty(part.bump) ? null : Picture(part.bump, true), part.kind == "eye" ? 0.12f : part.kind == "skin" ? 0.58f : part.kind == "boot" ? 0.6f : part.kind == "hair" ? 0.62f : 0.92f); m.name = key; m.SetFloat("_Vary", 0); m.SetFloat("_Fuller", 0.1f);
            if (part.kind == "hair") { m.SetFloat("_Cut", 0.42f); m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off); m.SetFloat("_Thin", 0.2f); } else if (part.kind == "eye") m.SetFloat("_Cut", 0.5f); else if (part.kind == "skin") m.SetColor("_Tint", new Color(0.86f, 0.78f, 0.74f)); else if (part.kind == "cloth") m.SetFloat("_Weave", part.picture.StartsWith("cap") || part.picture == "hat" ? 0.25f : part.picture.StartsWith("bib") ? 0.75f : 0.9f); return skins[key] = m;
        }

        static Texture2D Picture(string name, bool slopes)
        {
            if (pictures.TryGetValue(name, out var t)) return t; var file = Resources.Load<TextAsset>("People/" + name); t = new Texture2D(2, 2, TextureFormat.RGBA32, true, slopes) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            if (file != null && t.LoadImage(file.bytes)) { if (!slopes) t.Compress(true); t.Apply(false, true); } else Debug.LogWarning("No picture called " + name); return pictures[name] = t;
        }
    }
}
