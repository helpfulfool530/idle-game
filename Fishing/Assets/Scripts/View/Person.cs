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
            var mesh = new Mesh { name = name, indexFormat = v > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = p, normals = normal, uv = uv, boneWeights = w }; var binds = new Matrix4x4[text.bones.Length]; for (int i = 0; i < binds.Length; i++) { var h = text.bones[i].head; binds[i] = Matrix4x4.Translate(new Vector3(-h[0], -h[1], -h[2])); } mesh.bindposes = binds; mesh.subMeshCount = text.parts.Length; m = new Model { Text = text, Mesh = mesh, Skins = new Material[text.parts.Length] };
            for (int k = 0; k < text.parts.Length; k++) { var part = text.parts[k]; var t = new int[part.count]; for (int i = 0; i < t.Length; i++) t[i] = BitConverter.ToInt32(b, at + (part.first + i) * 4); mesh.SetTriangles(t, k, false); m.Skins[k] = Skin(part); }
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.UploadMeshData(false); return models[name] = m;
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
