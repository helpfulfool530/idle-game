using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Fishing.View
{
    /// <summary>The lake's surface, its mirror picture and the rings that spread on it.</summary>
    public sealed class WaterView
    {
        /// <summary>The surface is left out of its own mirror, and so are the angler's rod and hands.</summary>
        public const int WaterLayer = 4, HandLayer = 8;

        readonly Camera eye, mirror; readonly Material water; readonly List<Vector4> rings = new List<Vector4>(); readonly Vector4[] sent = new Vector4[24], floats = new Vector4[4]; int floating; RenderTexture picture;

        public WaterView(Camera eye)
        {
            this.eye = eye; water = Art.Water(); var s = new Shape();
            s.Quad(new Vector3(-150, 0, -112), new Vector3(150, 0, -112), new Vector3(150, 0, 112), new Vector3(-150, 0, 112), Vector3.up, Vector2.zero, Vector2.one);
            var g = Landscape.Still("water", s.Make("water"), water, null, false); g.layer = WaterLayer;

            var m = new GameObject("mirror"); mirror = m.AddComponent<Camera>(); mirror.depth = eye.depth - 5; mirror.cullingMask = ~((1 << WaterLayer) | (1 << HandLayer)); mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.black; mirror.allowMSAA = false;
            var more = m.AddComponent<UniversalAdditionalCameraData>(); more.renderPostProcessing = false; more.renderShadows = false; more.requiresColorOption = CameraOverrideOption.Off; more.requiresDepthOption = CameraOverrideOption.Off;
        }

        public void Ring(Vector3 at, float strength)
        {
            if (rings.Count >= sent.Length) rings.RemoveAt(0);
            rings.Add(new Vector4(at.x, at.z, 0, strength));
        }

        /// <summary>A float stands here in this frame. Its mirror picture must not come loose from it, however the water ripples.</summary>
        public void Float(Vector3 at) { if (floating < floats.Length) floats[floating++] = new Vector4(at.x, at.z, 0, 0); }

        public void Show(float dt)
        {
            water.SetVectorArray("_Floats", floats); water.SetInt("_FloatCount", floating); floating = 0;
            for (int i = rings.Count - 1; i >= 0; i--) { var r = rings[i]; r.z += dt; if (r.z > 5 * Mathf.Max(1, r.w)) rings.RemoveAt(i); else rings[i] = r; }
            for (int i = 0; i < rings.Count; i++) sent[i] = rings[i];
            water.SetVectorArray("_Rings", sent); water.SetInt("_RingCount", rings.Count);

            int w = Mathf.Max(64, eye.pixelWidth / 2), h = Mathf.Max(64, eye.pixelHeight / 2);
            if (picture == null || picture.width != w || picture.height != h)
            {
                if (picture != null) picture.Release();
                picture = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "mirror", wrapMode = TextureWrapMode.Clamp }; mirror.targetTexture = picture; water.SetTexture("_Mirror", picture);
            }
            // The world upside down, and left for right as well: turned over twice, its triangles still face the right way.
            var p = eye.transform.position; mirror.transform.position = new Vector3(p.x, -p.y, p.z);
            var view = eye.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1, -1, 1)); mirror.fieldOfView = eye.fieldOfView; mirror.nearClipPlane = eye.nearClipPlane; mirror.farClipPlane = eye.farClipPlane; mirror.aspect = eye.aspect;
            mirror.worldToCameraMatrix = view; mirror.ResetProjectionMatrix();
            Vector3 on = view.MultiplyPoint(new Vector3(0, 0.01f, 0)), up = view.MultiplyVector(Vector3.up).normalized; var plane = new Vector4(up.x, up.y, up.z, -Vector3.Dot(on, up));
            var flip = Matrix4x4.Scale(new Vector3(-1, 1, 1)); var plain = mirror.projectionMatrix;
            mirror.cullingMatrix = plain * view; mirror.projectionMatrix = flip * mirror.CalculateObliqueMatrix(plane);
        }
    }
}
