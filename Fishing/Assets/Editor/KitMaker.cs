using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fishing.View;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fishing.EditorTools
{
    /// <summary>Settings for everything that Tools/art brings into Assets/External.</summary>
    sealed class KitImport : AssetPostprocessor
    {
        static readonly string[] groundOnly = { "forest_leaves_04", "forest_leaves_02", "ganges_river_pebbles", "brown_mud_03", "Grass004", "Foliage001" };
        bool Ours => assetPath.StartsWith("Assets/External/") || assetPath.StartsWith("Assets/Generated/Kit/light/");
        public override uint GetVersion() => 3;

        void OnPreprocessModel()
        {
            if (!Ours) return; var i = (ModelImporter)assetImporter;
            i.importAnimation = false; i.importCameras = false; i.importLights = false; i.importBlendShapes = false; i.isReadable = true; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false;
        }

        void OnPreprocessTexture()
        {
            if (!Ours) return; var i = (TextureImporter)assetImporter; string f = Path.GetFileNameWithoutExtension(assetPath); bool normal = f.Contains("_nor"), mask = f.Contains("_arm"), cut = assetPath.EndsWith(".png") && f.Contains("_diff") && !f.Contains("_bark_"), light = assetPath.Contains("/light/");
            // These are read from their files into the ground's own arrays, so their own copies can stay tiny.
            if (groundOnly.Any(assetPath.Contains)) { i.maxTextureSize = 32; return; }
            i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !normal && !mask; i.wrapMode = light && f.Contains("_leaves_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; i.anisoLevel = 8; i.mipmapEnabled = true; i.mipmapFilter = TextureImporterMipFilter.KaiserFilter; i.maxTextureSize = 4096; i.npotScale = TextureImporterNPOTScale.ToNearest;
            i.alphaSource = cut ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; i.alphaIsTransparency = cut && !light; i.mipMapsPreserveCoverage = cut; i.alphaTestReferenceValue = KitMaker.Cut;
            i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7, compressionQuality = 50 });
        }
    }

    /// <summary>
    /// Makes Assets/Generated/Resources/Kit.asset, the scenery the game loads, out of Assets/External: the scans that
    /// Tools/art/fetch.py downloads and the light trees that Tools/art/lighten.py makes of the heavy ones.
    /// </summary>
    public static class KitMaker
    {
        public const float Cut = 0.35f;
        const string From = "Assets/External", To = "Assets/Generated/Kit";
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>(); static readonly List<Prop> props = new List<Prop>(); static readonly List<string> report = new List<string>();
        static Shader thing;

        /// <summary>How a kind of scenery is made: triangles for each level, metres at which it has shrunk away, how it moves.</summary>
        sealed class How { public int[] Levels; public Color Tint = Color.white; public float Fade, Sway, Flutter, Thin, Sink = -1; public bool Leaves, Blades; }

        static How Solid(params int[] levels) => new How { Levels = levels };
        static How Leafy(float fade, params int[] levels) => new How { Levels = levels, Fade = fade, Sway = 0.25f, Flutter = 0.006f, Thin = 0.6f, Leaves = true };

        [MenuItem("Fishing/Make the kit")]
        public static void Make()
        {
            materials.Clear(); props.Clear(); report.Clear(); if (AssetDatabase.IsValidFolder(To)) AssetDatabase.DeleteAsset(To); Directory.CreateDirectory(To); Directory.CreateDirectory("Assets/Generated/Resources"); AssetDatabase.Refresh();
            thing = Load("Thing"); Check();

            foreach (var (id, use) in new[] { ("fir_tree_01", "fir"), ("pine_tree_01", "pine"), ("fir_sapling_medium", "youngfir"), ("tree_small_02", "broadleaf"), ("fir_sapling", "seedling"), ("pine_sapling_small", "seedling"), ("searsia_lucida", "bush") }) Tree(id, use);

            var blades = Leafy(40, 600, 160); blades.Blades = true;
            Meadow("grass_medium_01", "grass", blades, 6, 0.85f, 0.30f, 3, 6, 70, 1.3f, "mid", "tall", "small"); var straw = Leafy(40, 600, 160); straw.Blades = true; straw.Tint = new Color(0.68f, 0.68f, 0.56f); Meadow("grass_medium_02", "drygrass", straw, 4, 0.75f, 0.42f, 3, 5, 80, 1.1f, "_c", "_d", "_e", "_b"); var tallBlades = Leafy(90, 600, 160); tallBlades.Blades = true; tallBlades.Tint = new Color(0.50f, 0.58f, 0.42f); Meadow("grass_medium_02", "sedge", tallBlades, 4, 0.70f, 0.80f, 2, 5, 70, 2.1f, "_c", "_d", "_e", "_b");
            Each("fern_02", "fern", Leafy(55, 1200, 420), n => true); Each("shrub_04", "shrub", Leafy(60, 2600, 700), n => true); Each("nettle_plant", "nettle", Leafy(30, 1500, 500), n => !n.Contains("small"));
            How Stone(params int[] levels) { var h = Solid(levels); h.Tint = new Color(0.70f, 0.75f, 0.82f); return h; } // greyer, for the Cascades
            Each("rock_moss_set_01", "boulder", Stone(5000, 1200, 260), n => true); Each("rock_moss_set_02", "rock", Stone(4000, 900, 200), n => true); Pile("rock_moss_set_01", "outcrop", Stone(9000, 2600, 700), 4);
            var lying = Solid(8000, 2000, 500); lying.Sink = 0.12f; Whole("tree_stump_01", "stump", Solid(8000, 2000, 500)); Whole("dead_tree_trunk", "log", lying); Whole("dead_tree_trunk_02", "log", lying, n => n.EndsWith("LOD0"));
            var twig = Solid(3000, 700); twig.Fade = 50; Each("dry_branches_medium_01", "branch", twig, n => true); Each("modular_wooden_pier", "pier", Solid(16000, 4000), n => n.Contains("section") && !n.EndsWith("05"));
            var thingOnDock = Solid(6000); thingOnDock.Sink = 0; Whole("wooden_crate_01", "crate", thingOnDock); Whole("wooden_bucket_01", "bucket", thingOnDock); Whole("folding_wooden_stool", "stool", thingOnDock); Whole("Lantern_01", "lantern", thingOnDock);

            var kit = ScriptableObject.CreateInstance<Kit>(); kit.Props = props.Where(p => p.Meshes.Length > 0).ToArray();
            (kit.GroundColour, kit.GroundNormal) = (Layers("diff", false), Layers("nor_gl", true));
            kit.Bark = Picture("bark_brown_02", "diff"); kit.BarkNormal = Picture("bark_brown_02", "nor_gl"); kit.Planks = Picture("wood_planks_grey", "diff"); kit.PlanksNormal = Picture("wood_planks_grey", "nor_gl"); kit.Rock = Picture("Rock030", "diff"); kit.RockNormal = Picture("Rock030", "nor_gl");
            Material Own(string name) { var s = Load(name); if (s == null) return null; var m = new Material(s) { enableInstancing = true }; AssetDatabase.CreateAsset(m, $"{To}/{name}.mat"); return m; }
            kit.Sky = Own("Sky"); kit.Ground = Own("Ground"); kit.Water = Own("Water"); kit.Fish = Own("Fish"); kit.Line = Own("Line"); kit.Thing = Own("Thing"); if (kit.Ground != null) { kit.Ground.SetTexture("_Albedo", kit.GroundColour); kit.Ground.SetTexture("_Normals", kit.GroundNormal); }
            const string at = "Assets/Generated/Resources/Kit.asset"; AssetDatabase.DeleteAsset(at); AssetDatabase.CreateAsset(kit, at); AssetDatabase.SaveAssets();
            File.WriteAllLines("kit.txt", report); Debug.Log($"BUILD kit: {kit.Props.Length} props, {materials.Count} materials");
        }

        static Shader Load(string name) => AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Resources/Shaders/{name}.shader");

        /// <summary>Compiles every pass of the game's shaders for Vulkan and says what is wrong with them.</summary>
        static void Check()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Resources/Shaders" }))
            {
                var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid)); var d = ShaderUtil.GetShaderData(s); int good = 0; var said = new HashSet<string>();
                foreach (var m in ShaderUtil.GetShaderMessages(s)) said.Add($"{m.severity} line {m.line}: {m.message}");
                for (int i = 0; i < d.SubshaderCount; i++) for (int p = 0; p < d.GetSubshader(i).PassCount; p++)
                    foreach (var words in new[] { new string[0], new[] { "INSTANCING_ON" }, new[] { "INSTANCING_ON", "_MAIN_LIGHT_SHADOWS_CASCADE", "_SHADOWS_SOFT_HIGH" } })
                        foreach (var kind in new[] { ShaderType.Vertex, ShaderType.Fragment })
                        {
                            var r = d.GetSubshader(i).GetPass(p).CompileVariant(kind, words, ShaderCompilerPlatform.Vulkan, BuildTarget.StandaloneLinux64); if (r.Success) good++;
                            foreach (var m in r.Messages) said.Add($"{m.severity} line {m.line}: {m.message}");
                        }
                Debug.Log($"BUILD shader {s.name}: {good} variants compiled{(said.Count == 0 ? "" : ", " + said.Count + " messages")}"); foreach (var m in said) Debug.Log($"BUILD shader {s.name} {m}");
            }
        }

        // ---- pictures and materials

        static Texture2D Picture(string folder, string kind, string name = null)
        {
            name = name ?? folder; var f = Directory.Exists($"{From}/{folder}") ? Directory.GetFiles($"{From}/{folder}").FirstOrDefault(x => !x.EndsWith(".meta") && System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(x), $"^{name}_{kind}(_\\dk)?$")) : null;
            return f == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'));
        }

        static Material Paint(string folder, string set, How how, Texture2D made = null)
        {
            if (materials.TryGetValue(set, out var m)) return m; string name = set; if (made == null && Picture(folder, "diff", name) == null) name = folder == "Lantern_01" ? "Lantern_01_brass" : folder;
            var c = made ?? Picture(folder, "diff", name); if (c == null) Debug.LogWarning($"BUILD no picture for {set}"); m = new Material(thing) { name = set, enableInstancing = true };
            m.SetTexture("_MainTex", c); m.SetTexture("_BumpMap", Picture(folder, folder == "light" ? "nor" : "nor_gl", name)); m.SetTexture("_MaskTex", Picture(folder, "arm", name)); m.SetFloat("_Rough", 1); m.SetFloat("_Bump", 1); m.SetFloat("_Fade", how.Fade); m.SetFloat("_Sway", how.Sway); m.SetFloat("_Flutter", how.Flutter); m.SetColor("_Tint", how.Tint);
            if (how.Leaves) { m.SetFloat("_Cut", Cut); m.SetFloat("_Fuller", 0); m.SetFloat("_Cull", 0); m.SetFloat("_Thin", how.Thin); m.SetFloat("_Vary", 0.25f); m.SetFloat("_Round", folder == "light" ? 0 : 0.4f); }
            AssetDatabase.CreateAsset(m, $"{To}/{set}.mat"); return materials[set] = m;
        }

        /// <summary>The six pictures of the ground, in the order in which Ground.shader counts them.</summary>
        static Texture2DArray Layers(string kind, bool normal)
        {
            const int size = 2048; var ids = new[] { "forest_leaves_04", "forest_leaves_02", "ganges_river_pebbles", "brown_mud_03", "Rock030", "Grass004" }; var format = normal ? TextureFormat.BC5 : TextureFormat.BC7;
            // Brightness and colour of each, so that the scans, taken in sun, go together under the forest's own light.
            var tone = new[] { (0.62f, 0.55f), (0.80f, 0.80f), (0.95f, 0.85f), (0.85f, 0.85f), (0.90f, 0.85f), (0.70f, 0.62f) };
            var all = new Texture2DArray(size, size, ids.Length, format, true, normal) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, filterMode = FilterMode.Trilinear, name = "Ground " + kind };
            for (int l = 0; l < ids.Length; l++)
            {
                var f = Directory.Exists($"{From}/{ids[l]}") ? Directory.GetFiles($"{From}/{ids[l]}", $"{ids[l]}_{kind}_*").FirstOrDefault(x => !x.EndsWith(".meta")) : null; if (f == null) { Debug.LogWarning("BUILD no ground picture " + ids[l]); return null; }
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, normal); t.LoadImage(File.ReadAllBytes(f));
                if (t.width != size || t.height != size) { Debug.LogWarning($"BUILD {f} is {t.width} by {t.height}"); return null; }
                var c = new Texture2D(size, size, TextureFormat.RGBA32, true, normal); var px = t.GetPixels(); if (!normal) { var (most, grey) = tone[l]; for (int i = 0; i < px.Length; i++) { float g = px[i].grayscale; px[i] = new Color(Mathf.Lerp(g, px[i].r, grey) * most, Mathf.Lerp(g, px[i].g, grey) * most, Mathf.Lerp(g, px[i].b, grey) * most); } } c.SetPixels(px); c.Apply(true); EditorUtility.CompressTexture(c, format, TextureCompressionQuality.Normal);
                for (int mip = 0; mip < c.mipmapCount; mip++) all.SetPixelData(c.GetPixelData<byte>(mip), mip, l);
                UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(c);
            }
            all.Apply(false, true); AssetDatabase.CreateAsset(all, $"{To}/Ground {kind}.asset"); return all;
        }

        // ---- the light trees

        static void Tree(string id, string use)
        {
            string f = $"{From}/light/{id}.bytes"; if (!File.Exists(f)) { Debug.LogWarning("BUILD no light trees " + id); return; }
            float tall = use == "seedling" || use == "bush" ? 3 : 1; var wood = new How { Sway = 0.0006f * tall * tall }; var leaf = new How { Sway = 0.0006f * tall * tall, Flutter = use == "seedling" ? 0.004f : 0.012f, Thin = 0.6f, Leaves = true }; if (use == "seedling") wood.Fade = leaf.Fade = 70;
            var paint = new[] { Paint("light", id + "_bark", wood), Paint("light", id + "_leaves", leaf) };
            using (var r = new BinaryReader(File.OpenRead(f)))
            {
                float[] Floats(int n) { var a = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; }
                int trees = r.ReadInt32();
                for (int t = 0; t < trees; t++)
                {
                    string name = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); var meshes = new List<Mesh>(); int levels = r.ReadInt32(); if (name == "") name = "a";
                    for (int l = 0; l < levels; l++)
                    {
                        int n = r.ReadInt32(); var p = Floats(3 * n); var q = Floats(3 * n); var g = Floats(4 * n); var u = Floats(2 * n); var s = Floats(n); var m = new Mesh { name = $"{id}_{name}_{l}", indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                        var P = new Vector3[n]; var N = new Vector3[n]; var G = new Vector4[n]; var U = new Vector2[n]; var C = new Color32[n];
                        for (int i = 0; i < n; i++) { P[i] = new Vector3(p[3 * i], p[3 * i + 1], p[3 * i + 2]); N[i] = new Vector3(q[3 * i], q[3 * i + 1], q[3 * i + 2]); G[i] = new Vector4(g[4 * i], g[4 * i + 1], g[4 * i + 2], g[4 * i + 3]); U[i] = new Vector2(u[2 * i], u[2 * i + 1]); byte b = (byte)Mathf.Clamp(s[i] * 255, 0, 255); C[i] = new Color32(b, b, b, 255); }
                        m.vertices = P; m.normals = N; m.tangents = G; m.uv = U; m.colors32 = C; int parts = r.ReadInt32(); m.subMeshCount = parts;
                        for (int k = 0; k < parts; k++) { var T = new int[r.ReadInt32()]; Buffer.BlockCopy(r.ReadBytes(T.Length * 4), 0, T, 0, T.Length * 4); m.SetTriangles(T, k, false); }
                        m.RecalculateBounds(); meshes.Add(m);
                    }
                    Keep(id, name, use, meshes, paint);
                }
            }
        }

        // ---- the other scans

        static void Each(string id, string use, How how, Func<string, bool> which)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{From}/{id}/{id}.fbx"); if (root == null) { Debug.LogWarning("BUILD no model " + id); return; }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) if (which(r.name)) One(id, r.name.Replace(id + "_", "").Replace("_LOD0", ""), use, how, new[] { r });
        }

        static void Whole(string id, string use, How how, Func<string, bool> which = null)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{From}/{id}/{id}.fbx"); if (root == null) { Debug.LogWarning("BUILD no model " + id); return; }
            One(id, "a", use, how, root.GetComponentsInChildren<MeshRenderer>(true).Where(r => which == null || which(r.name)).ToArray());
        }

        static void One(string id, string name, string use, How how, MeshRenderer[] pieces, Matrix4x4[] places = null)
        {
            // Everything goes into one mesh in metres, upright, one submesh for each set of pictures.
            var sets = new List<string>(); var P = new List<Vector3>(); var N = new List<Vector3>(); var G = new List<Vector4>(); var U = new List<Vector2>(); var T = new List<List<int>>();
            for (int i0 = 0; i0 < pieces.Length; i0++)
            {
                var r = pieces[i0]; var m = r.GetComponent<MeshFilter>().sharedMesh; var turn = r.transform.localToWorldMatrix; if (places != null) { turn.SetColumn(3, new Vector4(0, 0, 0, 1)); turn = places[i0] * turn; } var flat = turn.inverse.transpose; int first = P.Count; bool mirror = turn.determinant < 0;
                P.AddRange(m.vertices.Select(v => turn.MultiplyPoint3x4(v))); N.AddRange(m.normals.Select(v => flat.MultiplyVector(v).normalized)); G.AddRange(m.tangents.Select(v => { var d = turn.MultiplyVector(v).normalized; return new Vector4(d.x, d.y, d.z, mirror ? -v.w : v.w); })); U.AddRange(m.uv);
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    string set = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]?.name ?? id; if (Picture(id, "diff", set) == null) set = id == "Lantern_01" ? "Lantern_01_brass" : id; int k = sets.IndexOf(set); if (k < 0) { k = sets.Count; sets.Add(set); T.Add(new List<int>()); }
                    var tri = m.GetTriangles(s, true); for (int i = 0; i < tri.Length; i += 3) { T[k].Add(first + tri[i]); T[k].Add(first + tri[mirror ? i + 2 : i + 1]); T[k].Add(first + tri[mirror ? i + 1 : i + 2]); }
                }
            }
            var box = new Bounds(P[0], Vector3.zero); foreach (var p in P) box.Encapsulate(p); float ground = how.Sink >= 0 ? box.min.y + how.Sink * box.size.y : 0; var shift = new Vector3(-box.center.x, -ground, -box.center.z); for (int i = 0; i < P.Count; i++) P[i] += shift;

            var meshes = new List<Mesh>(); int all = T.Sum(t => t.Count / 3);
            var full = new Mesh { name = $"{id}_{name}_0", indexFormat = P.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = T.Count }; full.SetVertices(P); full.SetNormals(N); full.SetTangents(G); full.SetUVs(0, U); for (int k = 0; k < T.Count; k++) full.SetTriangles(T[k], k); full.RecalculateBounds();
            for (int l = 0; l < how.Levels.Length; l++)
            {
                int most = how.Levels[l]; Mesh m = null;
                if (how.Leaves) m = Fewer(full, most, how.Blades);
                else if (all <= most) { if (l == 0) m = UnityEngine.Object.Instantiate(full); }
                else m = Coarser(full, most);
                if (m == null) continue; m.name = $"{id}_{name}_{l}"; MeshUtility.Optimize(m); m.RecalculateBounds(); meshes.Add(m);
            }
            UnityEngine.Object.DestroyImmediate(full); Keep(id, name, use, meshes, sets.Select(s => Paint(id, s, how)).ToArray());
        }

        /// <summary>Crags: one great boulder with smaller ones leaning on it. The scan of a real rock face is a thin shell, open behind.</summary>
        static void Pile(string id, string use, How how, int piles)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{From}/{id}/{id}.fbx"); if (root == null) { Debug.LogWarning("BUILD no model " + id); return; }
            var from = root.GetComponentsInChildren<MeshRenderer>(true); var dice = new System.Random(4); float Dice(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
            for (int n = 0; n < piles; n++)
            {
                var pieces = new List<MeshRenderer>(); var places = new List<Matrix4x4>(); int many = 5 + n % 2;
                for (int i = 0; i < many; i++) { float a = 137.5f * i + Dice(-25, 25), far = i == 0 ? 0 : Dice(1.5f, 2.7f), s = i == 0 ? Dice(1.7f, 2.1f) : Dice(0.9f, 1.5f); pieces.Add(from[(n * 2 + i) % from.Length]); places.Add(Matrix4x4.TRS(Quaternion.Euler(0, a, 0) * new Vector3(0, 0, far) + Vector3.up * (i == 0 ? 0.5f : Dice(-0.2f, 0.2f)), Quaternion.Euler(Dice(-14, 14), Dice(0, 360), Dice(-14, 14)), new Vector3(s, s * (i == 0 ? 1.35f : 1.15f), s))); }
                One(id, "pile" + (char)('a' + n), use, how, pieces.ToArray(), places.ToArray());
            }
        }

        /// <summary>
        /// Patches of grass. Close by, a few of the scanned tufts stand among leaning cards; farther off the cards stand alone.
        /// The cards carry a picture of many more of the same tufts, seen from the front.
        /// </summary>
        static void Meadow(string id, string use, How how, int patches, float wide, float tall, int tufts, int cards, int stand, float size, params string[] kinds)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{From}/{id}/{id}.fbx"); if (root == null) { Debug.LogWarning("BUILD no model " + id); return; }
            var from = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => kinds.Any(k => r.name.Contains(k))).Select(r => { var m = UnityEngine.Object.Instantiate(r.GetComponent<MeshFilter>().sharedMesh); var turn = r.transform.localToWorldMatrix; turn.SetColumn(3, new Vector4(0, 0, 0, 1)); var up = new Mesh { indexFormat = IndexFormat.UInt32 }; up.CombineMeshes(new[] { new CombineInstance { mesh = m, transform = turn } }, true, true); return up; }).ToArray();
            var dice = new System.Random(9); float Dice(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble()); const int cells = 4; var photo = Photograph(id, use, from, cells, wide, tall, stand, size, Dice); var paint = new[] { Paint(id, $"{id}_{use}", how), Paint("light", $"{id}_{use}_cards", how, photo) };
            for (int n = 0; n < patches; n++)
            {
                var spots = Enumerable.Range(0, tufts).Select(i => { float a = 2.4f * i + Dice(0, 0.8f), d = 0.4f * wide * Mathf.Sqrt((i + 0.4f) / tufts); return (from[dice.Next(from.Length)], Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), Quaternion.Euler(0, Dice(0, 360), 0), Vector3.one * size * Dice(0.8f, 1.2f))); }).ToArray();
                var lean = Enumerable.Range(0, cards).Select(i => (turn: 137.5f * i + Dice(-20, 20), tip: Dice(8, 30), high: Dice(0.8f, 1.1f), off: Dice(0.05f, 0.28f) * wide, cell: (i + n) % cells, flip: dice.Next(2) == 0)).ToArray(); var meshes = new List<Mesh>();
                for (int l = 0; l < 2; l++)
                {
                    var flat = new Shape(); int steps = l == 0 ? 3 : 1;
                    foreach (var c in lean.Take(l == 0 ? cards : Mathf.Max(3, cards - 2)))
                    {
                        var q = Quaternion.Euler(0, c.turn, 0); int first = flat.P.Count; float u0 = (c.cell + 0.01f) / cells, u1 = (c.cell + 0.99f) / cells; if (c.flip) (u0, u1) = (u1, u0);
                        for (int y = 0; y <= steps; y++) for (int x = -1; x <= 1; x += 2) { float t = y / (float)steps, bend = Mathf.Sin(c.tip * Mathf.Deg2Rad) * (0.4f * t + 0.6f * t * t); flat.Point(q * new Vector3(x * wide / 2, tall * c.high * t * (1 - 0.35f * bend * t) - 0.03f, c.off + tall * bend), (Vector3.up + q * Vector3.forward * 0.35f).normalized, new Vector2(x < 0 ? u0 : u1, 0.005f + 0.99f * t)); }
                        for (int y = 0; y < steps; y++) { int b = first + 2 * y; flat.Tri(b, b + 2, b + 1); flat.Tri(b + 1, b + 2, b + 3); }
                    }
                    var card = flat.Make("cards", true); var all = new Mesh { name = $"{id}_{use}{n}_{l}" };
                    if (l == 0) { var real = new Mesh(); real.CombineMeshes(spots.Select(s => new CombineInstance { mesh = Fewer(s.Item1, how.Levels[0] / tufts, true), transform = s.Item2 }).ToArray(), true, true); all.CombineMeshes(new[] { new CombineInstance { mesh = real }, new CombineInstance { mesh = card } }, false, false); }
                    else { all.vertices = card.vertices; all.normals = card.normals; all.tangents = card.tangents; all.uv = card.uv; all.subMeshCount = 2; all.SetTriangles(card.triangles, 1); }
                    all.RecalculateBounds(); meshes.Add(all);
                }
                Keep(id, use + (char)('a' + n), use, meshes, paint);
            }
        }

        /// <summary>Draws rows of tufts from the front, without a graphics card, so that it works everywhere.</summary>
        static Texture2D Photograph(string id, string use, Mesh[] from, int cells, float wide, float tall, int stand, float size, Func<float, float, float> dice)
        {
            const int one = 512, fine = 2; int W = one * fine, H = Mathf.NextPowerOfTwo(Mathf.RoundToInt(one * tall / wide * 0.8f)) * fine; float sx = W / wide, sy = H / tall; var look = new Texture2D(2, 2, TextureFormat.RGBA32, false); look.LoadImage(File.ReadAllBytes(Directory.GetFiles($"{From}/{id}", $"{id}_diff_*.png")[0])); var ink = look.GetPixels32(); int iw = look.width, ih = look.height;
            var made = new Texture2D(one * cells, H / fine, TextureFormat.RGBA32, false); var shapes = from.Select(m => (m.vertices, m.uv, m.triangles)).ToArray();
            for (int cell = 0; cell < cells; cell++)
            {
                var near = new float[W * H]; var c = new Color[W * H]; for (int i = 0; i < near.Length; i++) near[i] = -1e9f;
                for (int n = 0; n < stand; n++)
                {
                    float at = (dice(-1, 1) + dice(-0.6f, 0.6f)) / 1.6f * 0.42f, z = dice(-0.1f, 0.1f), s = size * dice(0.65f, 1.2f) * (1 - 0.9f * Mathf.Abs(at)), tone = dice(0.82f, 1.12f); var (p, u, t) = shapes[Mathf.Min((int)dice(0, shapes.Length), shapes.Length - 1)]; var q = Quaternion.Euler(0, dice(0, 360), 0);
                    // Those behind stand higher, or the foot of the picture would be one straight edge on the ground.
                    float rise = tall * (Mathf.InverseLerp(0.1f, -0.1f, z) * 0.16f + dice(0, 0.10f)); var v = p.Select(k => q * k * s + new Vector3(at * wide + wide / 2, rise, z)).ToArray();
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 A = v[t[i]], B = v[t[i + 1]], C = v[t[i + 2]]; if (Mathf.Min(A.x, B.x, C.x) < 0.004f || Mathf.Max(A.x, B.x, C.x) > wide - 0.004f) continue; Vector2 a = new Vector2(A.x * sx, A.y * sy), b = new Vector2(B.x * sx, B.y * sy), d = new Vector2(C.x * sx, C.y * sy); float area = (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x); if (Mathf.Abs(area) < 1e-6f) continue;
                        int x0 = Mathf.Max(0, (int)Mathf.Min(a.x, b.x, d.x)), x1 = Mathf.Min(W - 1, (int)Mathf.Max(a.x, b.x, d.x)), y0 = Mathf.Max(0, (int)Mathf.Min(a.y, b.y, d.y)), y1 = Mathf.Min(H - 3, (int)Mathf.Max(a.y, b.y, d.y));
                        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                        {
                            float X = x + 0.5f, Y = y + 0.5f, g = ((X - a.x) * (d.y - a.y) - (Y - a.y) * (d.x - a.x)) / area, h = ((b.x - a.x) * (Y - a.y) - (b.y - a.y) * (X - a.x)) / area; if (g < 0 || h < 0 || g + h > 1) continue;
                            float deep = A.z + (B.z - A.z) * g + (C.z - A.z) * h; int o = y * W + x; if (deep <= near[o]) continue; var uv = u[t[i]] * (1 - g - h) + u[t[i + 1]] * g + u[t[i + 2]] * h; Color k = ink[Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1) * ih), 0, ih - 1) * iw + Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1) * iw), 0, iw - 1)]; if (k.a < 0.4f || Y < H * 0.22f && Mathf.Repeat(Mathf.Sin((x / 5) * 12.9898f + cell * 7) * 43758.5453f, 1) > Y / (H * 0.22f) + 0.25f) continue;
                            // Darker at the foot, where the others stand in the light.
                            near[o] = deep; float lit = tone * Mathf.Lerp(0.6f, 1.05f, Mathf.Clamp01(Y / H * 1.7f)) * Mathf.Lerp(0.8f, 1, Mathf.InverseLerp(-0.12f, 0.08f, deep)); c[o] = new Color(k.r * lit, k.g * lit, k.b * lit, 1);
                        }
                    }
                }
                var mean = new Color(0, 0, 0, 0); foreach (var k in c) mean += k; mean /= Mathf.Max(mean.a, 1); var small = new Color[one * H / fine];
                for (int y = 0; y < H / fine; y++) for (int x = 0; x < one; x++) { var k = new Color(0, 0, 0, 0); for (int j = 0; j < fine * fine; j++) k += c[(y * fine + j / fine) * W + x * fine + j % fine]; float a = k.a / (fine * fine); small[y * one + x] = a > 0 ? new Color(k.r / k.a, k.g / k.a, k.b / k.a, a) : new Color(mean.r, mean.g, mean.b, 0); }
                made.SetPixels(cell * one, 0, one, H / fine, small);
            }
            string file = $"{To}/light/{id}_{use}_leaves_diff.png"; Directory.CreateDirectory(To + "/light"); File.WriteAllBytes(file, made.EncodeToPNG()); AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport); UnityEngine.Object.DestroyImmediate(look); UnityEngine.Object.DestroyImmediate(made); return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }

        static int Count(Mesh m) { int n = 0; for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3; return n; }

        /// <summary>Unity's own coarser shapes, for solid things: the finest that is no more than a little over the wish.</summary>
        static Mesh Coarser(Mesh full, int most)
        {
            var m = UnityEngine.Object.Instantiate(full); MeshLodUtility.GenerateMeshLods(m, -1); int pick = 0;
            for (int l = 0; l < m.lodCount; l++) { int n = 0; for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s, l) / 3; pick = l; if (n <= most * 1.04f) break; }
            var parts = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) parts.Add(m.GetTriangles(s, pick, true)); var o = Compact(full, parts, null); UnityEngine.Object.DestroyImmediate(m); return o;
        }

        /// <summary>
        /// Fewer blades or leaves, each a little wider, since a coarser shape of a leaf is no leaf. Every single leaf is a
        /// piece of its own in these scans; the biggest pieces, which are the stems, stay.
        /// </summary>
        static Mesh Fewer(Mesh full, int most, bool blades)
        {
            var P = full.vertices; var near = new Dictionary<Vector3Int, int>(); var up = Enumerable.Range(0, P.Length).ToArray(); int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            for (int i = 0; i < P.Length; i++) { var k = Vector3Int.RoundToInt(P[i] * 20000); if (near.TryGetValue(k, out int j)) up[Top(i)] = Top(j); else near[k] = i; }
            var parts = Enumerable.Range(0, full.subMeshCount).Select(s => full.GetTriangles(s)).ToArray(); foreach (var t in parts) for (int i = 0; i < t.Length; i += 3) { up[Top(t[i + 1])] = Top(t[i]); up[Top(t[i + 2])] = Top(t[i]); }
            var size = new Dictionary<int, int>(); foreach (var t in parts) for (int i = 0; i < t.Length; i += 3) { int k = Top(t[i]); size.TryGetValue(k, out int n); size[k] = n + 1; }
            int all = size.Values.Sum(); if (all <= most) { var same = UnityEngine.Object.Instantiate(full); return same; }
            // The order is by chance but always the same one.
            var keep = new HashSet<int>(); int left = most; var r = new System.Random(5); var order = size.Keys.OrderBy(k => k).Select(k => (k, r.NextDouble())).OrderBy(x => x.Item2).Select(x => x.k).ToList();
            foreach (var k in order) if (size[k] <= left) { keep.Add(k); left -= size[k]; }
            if (keep.Count < 4) return Coarser(full, most);
            float kept = (most - left) / (float)all, wider = Mathf.Min(Mathf.Pow(1 / kept, blades ? 0.8f : 0.45f), blades ? 3.2f : 1.9f); var points = (Vector3[])P.Clone();
            var member = new Dictionary<int, List<int>>(); for (int i = 0; i < P.Length; i++) { int k = Top(i); if (!keep.Contains(k)) continue; if (!member.TryGetValue(k, out var l)) member[k] = l = new List<int>(); l.Add(i); }
            var normals = full.normals;
            foreach (var l in member.Values)
            {
                var mid = Vector3.zero; foreach (int i in l) mid += P[i]; mid /= l.Count; var lowest = l.OrderBy(i => P[i].y).First();
                if (blades)
                {
                    // Wider only across: a blade's width lies level, at right angles to the way it leans.
                    var n = Vector3.zero; foreach (int i in l) n += normals[i]; var tall = P[l.OrderByDescending(i => (P[i] - P[lowest]).sqrMagnitude).First()] - P[lowest]; var across = Vector3.Cross(tall, n).normalized;
                    foreach (int i in l) { var d = P[i] - mid; float along = Vector3.Dot(tall, d) / Mathf.Max(tall.sqrMagnitude, 1e-9f); var spine = d - along * tall; points[i] = P[i] + across * Vector3.Dot(spine, across) * (wider - 1); }
                }
                else foreach (int i in l) points[i] = P[lowest] + (P[i] - P[lowest]) * wider;
            }
            return Compact(full, parts.Select(t => { var o = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (keep.Contains(Top(t[i]))) { o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); } return o.ToArray(); }).ToList(), points);
        }

        /// <summary>A mesh of only those points that the triangles use.</summary>
        static Mesh Compact(Mesh full, List<int[]> parts, Vector3[] points)
        {
            var at = new Dictionary<int, int>(); var old = new List<int>(); foreach (var t in parts) for (int i = 0; i < t.Length; i++) { if (!at.TryGetValue(t[i], out int k)) { at[t[i]] = k = old.Count; old.Add(t[i]); } t[i] = k; }
            T[] Take<T>(T[] a) => old.Select(i => a[i]).ToArray(); var m = new Mesh { indexFormat = old.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = Take(points ?? full.vertices), normals = Take(full.normals), tangents = Take(full.tangents), uv = Take(full.uv), subMeshCount = parts.Count };
            for (int s = 0; s < parts.Count; s++) m.SetTriangles(parts[s], s, false); m.RecalculateBounds(); return m;
        }

        static void Keep(string id, string name, string use, List<Mesh> meshes, Material[] paint)
        {
            string at = $"{To}/{id}_{name}.asset"; for (int l = 0; l < meshes.Count; l++) if (l == 0) AssetDatabase.CreateAsset(meshes[0], at); else AssetDatabase.AddObjectToAsset(meshes[l], at);
            var size = meshes[0].bounds.size; props.Add(new Prop { Id = $"{id}/{name}", Use = use, Meshes = meshes.ToArray(), Materials = paint, Size = size });
            report.Add($"{id}/{name}\t{use}\t{string.Join(" / ", meshes.Select(Count))}\t{size.x:F2} x {size.y:F2} x {size.z:F2} m, lowest {meshes[0].bounds.min.y:F2}\t{string.Join(", ", paint.Select(p => p.name))}");
        }
    }
}
