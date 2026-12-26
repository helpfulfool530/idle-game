using Fishing.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fishing.View
{
    /// <summary>Turns the hour and the weather into light, colours, mist, wind and rain.</summary>
    public sealed class SkyView
    {
        // Colours of a clear sky by the sun's height in degrees, in linear light: straight up, at the horizon, and the sun itself.
        static readonly float[] height = { -18, -9, -3, 1, 6, 16, 60 };
        static readonly Vector3[] zenith = { V(0.0016f, 0.0024f, 0.0062f), V(0.010f, 0.018f, 0.048f), V(0.045f, 0.075f, 0.17f), V(0.085f, 0.14f, 0.29f), V(0.12f, 0.21f, 0.42f), V(0.13f, 0.26f, 0.55f), V(0.11f, 0.25f, 0.60f) };
        static readonly Vector3[] horizon = { V(0.0028f, 0.0040f, 0.0080f), V(0.040f, 0.040f, 0.062f), V(0.30f, 0.19f, 0.16f), V(0.62f, 0.38f, 0.24f), V(0.66f, 0.52f, 0.38f), V(0.55f, 0.60f, 0.64f), V(0.46f, 0.60f, 0.74f) };
        static readonly Vector3[] sunlight = { V(0, 0, 0), V(0, 0, 0), V(0.05f, 0.02f, 0.01f), V(1.0f, 0.36f, 0.12f), V(2.0f, 1.15f, 0.55f), V(2.9f, 2.25f, 1.5f), V(3.5f, 3.2f, 2.75f) };
        static Vector3 V(float r, float g, float b) => new Vector3(r, g, b);

        /// <summary>Held here, for only the shaders use them, and Unity clears away what no script holds when the angler walks to the other water. Then the tarn lay without a ripple.</summary>
        readonly Texture2D noise = Art.Noise(), waves = Art.Waves();
        readonly Light light; readonly Transform dome, rain; readonly ParticleSystem drops; readonly ColorAdjustments grade;
        float under; Vector2 drift; bool lampOn; readonly RenderTexture clouds; readonly Material draws; Vector3 drawnFor; float drawnCover = -1; int column; const int Columns = 32;

        /// <summary>How dark it is, from 0 (day) to 1 (night), and the rain, for the sounds.</summary>
        public float Night, Rain, Wind;
        /// <summary>How long the waves have run. The boats ask for it, so that they ride the same ones.</summary>
        public float Seconds { get; private set; }

        public SkyView(Camera eye)
        {
            var g = new GameObject("Sun"); light = g.AddComponent<Light>(); light.type = LightType.Directional; light.shadows = LightShadows.Soft; light.shadowBias = 0.6f; light.shadowNormalBias = 0.5f;
            RenderSettings.sun = light; RenderSettings.fog = false; RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
            Shader.SetGlobalTexture("_Noise", noise); Shader.SetGlobalTexture("_Waves", waves);
            clouds = new RenderTexture(4096, 1024, 0, RenderTextureFormat.ARGBHalf) { name = "clouds", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; clouds.Create(); Shader.SetGlobalTexture("_CloudMap", clouds);
            draws = new Material(Art.Shader("Clouds")); draws.SetVector("_CloudSize", new Vector4(clouds.width, clouds.height)); draws.SetTexture("_CloudBody", Art.Cloud());

            var s = new Shape();
            for (int y = 0; y <= 16; y++) for (int x = 0; x <= 24; x++) { float a = x * Mathf.PI / 12, b = y * Mathf.PI / 16; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); s.Point(d, -d, Vector2.zero); }
            for (int y = 0; y < 16; y++) for (int x = 0; x < 24; x++) { int i = y * 25 + x; s.Tri(i, i + 1, i + 25); s.Tri(i + 1, i + 26, i + 25); }
            dome = Landscape.Still("sky", s.Make("sky"), Art.Sky(), null, false).transform; dome.localScale = Vector3.one * 1800; dome.GetComponent<MeshRenderer>().receiveShadows = false;

            rain = new GameObject("rain").transform; drops = rain.gameObject.AddComponent<ParticleSystem>(); drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main; main.loop = true; main.startLifetime = 1.1f; main.startSpeed = 0; main.startSize = 0.012f; main.maxParticles = 6000; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(1, 1, 1, 0.35f);
            var shape = drops.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(26, 0.1f, 26);
            var fall = drops.velocityOverLifetime; fall.enabled = true; fall.space = ParticleSystemSimulationSpace.World; fall.x = 0; fall.y = -9; fall.z = 0;
            var look = rain.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = 0.045f; look.lengthScale = 1; look.sharedMaterial = Art.Line(new Color(0.75f, 0.8f, 0.85f, 0.5f)); look.shadowCastingMode = ShadowCastingMode.Off;
            drops.Play();

            var v = new GameObject("grade").AddComponent<Volume>(); v.isGlobal = true; var profile = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = profile;
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.35f); bloom.threshold.Override(1.1f); bloom.scatter.Override(0.65f);
            grade = profile.Add<ColorAdjustments>(true); grade.postExposure.Override(0); grade.contrast.Override(2); grade.saturation.Override(4);
            var edge = profile.Add<Vignette>(true); edge.intensity.Override(0.17f); edge.smoothness.Override(0.5f);
            soft = profile.Add<DepthOfField>(true); soft.mode.Override(DepthOfFieldMode.Gaussian); soft.gaussianStart.Override(0); soft.gaussianEnd.Override(0.5f); soft.gaussianMaxRadius.Override(1.5f); soft.highQualitySampling.Override(true); soft.active = false;
        }
        DepthOfField soft;
        /// <summary>Blurs everything before the eyes: 0 not at all, 1 fully.</summary>
        public void Blur(float much) { bool on = much > 0.02f; if (soft.active != on) soft.active = on; if (on) { soft.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, much)); soft.gaussianEnd.Override(Mathf.Lerp(40, 0.5f, Mathf.Sqrt(much))); } }

        /// <summary>Draws the clouds anew, a few columns of their picture each frame, or all of it when the hour has jumped.</summary>
        void Clouds(Vector3 sun, float cover)
        {
            bool all = (sun - drawnFor).sqrMagnitude > 0.0009f || Mathf.Abs(cover - drawnCover) > 0.06f; if (all) column = 0; if (column == 0) { drawnFor = sun; drawnCover = cover; }
            int wide = clouds.width / Columns; var c = CommandBufferPool.Get("clouds"); c.SetRenderTarget(clouds); c.SetViewport(new Rect(all ? 0 : column * wide, 0, all ? clouds.width : wide, clouds.height));
            c.EnableScissorRect(new Rect(all ? 0 : column * wide, 0, all ? clouds.width : wide, clouds.height)); c.DrawProcedural(Matrix4x4.identity, draws, 0, MeshTopology.Triangles, 3); c.DisableScissorRect(); Graphics.ExecuteCommandBuffer(c); CommandBufferPool.Release(c); column = (column + 1) % Columns;
        }

        static Vector3 At(Vector3[] table, float deg)
        {
            if (deg <= height[0]) return table[0];
            for (int i = 1; i < height.Length; i++) if (deg < height[i]) return Vector3.Lerp(table[i - 1], table[i], Mathf.InverseLerp(height[i - 1], height[i], deg));
            return table[table.Length - 1];
        }

        public void Lamp(bool on) => lampOn = on;

        public void Show(World world, Transform eye, float dt)
        {
            Seconds += dt; var w = world.Weather; Sky.Sun(world.Hours, out float up, out float bearing); float deg = up * Mathf.Rad2Deg;
            Vector3 Dir(float h, float b) => new Vector3(Mathf.Sin(b) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(b) * Mathf.Cos(h));
            Vector3 top = At(zenith, deg), side = At(horizon, deg), sun = At(sunlight, deg), toSun = Dir(up, bearing);

            // Cloud takes the colour out and evens the light.
            float cover = w.Cloud, thick = M.Smooth(0.35f, 1, cover), grey = (top.x + top.y + top.z + side.x + side.y + side.z) / 6;
            top = Vector3.Lerp(top, V(0.95f, 1, 1.06f) * grey * 0.85f, thick * 0.85f) * (1 - 0.35f * thick); side = Vector3.Lerp(side, V(0.98f, 1, 1.03f) * grey, thick * 0.8f) * (1 - 0.3f * thick);
            var beam = sun * (1 - 0.93f * M.Smooth(0.45f, 0.95f, cover));

            // At night the moon takes over, dim and blue.
            var moon = Dir(0.75f, 2.6f); bool night = deg < -4; float moonlight = M.Smooth(-4, -12, deg) * (1 - 0.8f * thick);
            var from = night ? moon : toSun.y < 0.03f ? new Vector3(toSun.x, 0.03f, toSun.z).normalized : toSun; if (night) beam = V(0.030f, 0.042f, 0.070f) * moonlight;
            if (night) { top += V(0.0016f, 0.0024f, 0.0045f) * moonlight; side += V(0.002f, 0.003f, 0.005f) * moonlight; }
            light.transform.rotation = Quaternion.LookRotation(-from); float most = Mathf.Max(beam.x, beam.y, beam.z, 1e-4f);
            light.color = new Color(beam.x / most, beam.y / most, beam.z / most).gamma; light.intensity = most; light.useColorTemperature = false;

            Night = M.Smooth(2, -10, deg); Rain = w.Rain; Wind = Mathf.Clamp01(w.Wind / 5.5f);
            drift += new Vector2(Mathf.Cos(w.WindAngle), Mathf.Sin(w.WindAngle)) * dt * (0.0006f + 0.0002f * w.Wind);
            void Set(string name, Vector3 c, float a = 0) => Shader.SetGlobalVector(name, new Vector4(c.x, c.y, c.z, a));
            Set("_Zenith", top); Set("_Horizon", side); Set("_SunDir", from); Set("_SunDisc", beam); Set("_SunGlow", night ? beam * 0.6f : Vector3.Scale(sun, V(0.5f, 0.33f, 0.2f)) * Mathf.Lerp(1, 0.35f, M.Smooth(5, 40, deg)) * (1 - 0.8f * thick));
            float bounce = Mathf.Clamp01(up) * (1 - thick); Set("_GroundLight", side * 0.16f + Vector3.Scale(beam, V(0.045f, 0.045f, 0.025f)) * bounce);
            Shader.SetGlobalVector("_Air", new Vector4(0.0008f + 0.0035f * w.Rain + 0.0007f * cover, (Lake.Runs ? 0.020f : 0.013f) * w.Mist, Lake.Runs ? 2.4f : 3.6f, Mathf.Clamp01(w.Rain * 2.5f)));
            Shader.SetGlobalVector("_WindNow", new Vector4(Mathf.Cos(w.WindAngle), Mathf.Sin(w.WindAngle), Wind, Seconds));
            Shader.SetGlobalVector("_Clouds", new Vector4(cover, drift.x, drift.y, 1.25f)); Shader.SetGlobalVector("_Stars", new Vector4(M.Smooth(-6, -14, deg) * 0.05f, 0, 0, 0));
            Clouds(from, cover);
            var lamp = eye.position + eye.up * 0.12f; Shader.SetGlobalVector("_LampPos", lamp); Shader.SetGlobalVector("_LampDir", (eye.forward - eye.up * 0.05f).normalized); Set("_LampLight", lampOn ? V(1.6f, 1.45f, 1.15f) * Mathf.Lerp(0.4f, 1, Night) : Vector3.zero);

            // Eyes grow used to the dark, though never quite.
            under = Mathf.MoveTowards(under, M.Smooth(6, 16, Lake.FromShore(eye.position.x, eye.position.z)) * (Lake.High ? 0.25f : 1), dt * 0.35f); grade.postExposure.value = Mathf.Lerp(0.15f + 0.35f * thick + 0.6f * under, 2.1f, Night);
            dome.position = eye.position; rain.position = eye.position + Vector3.up * 8;
            var emit = drops.emission; emit.rateOverTime = w.Rain * 4200; var fall = drops.velocityOverLifetime; fall.x = Mathf.Cos(w.WindAngle) * w.Wind * 0.5f; fall.y = -9; fall.z = Mathf.Sin(w.WindAngle) * w.Wind * 0.5f;
        }
    }
}
