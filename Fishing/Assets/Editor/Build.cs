using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fishing.EditorTools
{
    /// <summary>
    /// Sets the project up and builds it, from the command line. Tools/local/build.sh runs Prepare in one start of the
    /// editor and Linux in the next, because the graphics settings only take hold when the editor starts again.
    /// </summary>
    public static class Build
    {
        const string Scene = "Assets/Generated/Lake.unity";

        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Generated"); Directory.CreateDirectory("Assets/Settings"); AssetDatabase.Refresh();
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "Cedar Hollow"; PlayerSettings.productName = "Cedar Hollow Fishing"; PlayerSettings.runInBackground = true; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.gpuSkinning = false; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLCore });
            Set("ProjectSettings/ProjectSettings.asset", "activeInputHandler", 1); Set("ProjectSettings/GraphicsSettings.asset", "m_InstancingStripping", 2); Set("ProjectSettings/GraphicsSettings.asset", "m_FogStripping", 1);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Renderer.asset");
            if (renderer == null) { renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); AssetDatabase.CreateAsset(renderer, "Assets/Settings/Renderer.asset"); }
            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP.asset"); if (pipe == null) { pipe = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(pipe, "Assets/Settings/URP.asset"); }
            pipe.supportsCameraDepthTexture = true; pipe.supportsCameraOpaqueTexture = true; pipe.supportsHDR = true; pipe.msaaSampleCount = 4; pipe.shadowDistance = 110; pipe.shadowCascadeCount = 4; pipe.mainLightShadowmapResolution = 4096; pipe.useSRPBatcher = true;
            var o = new SerializedObject(pipe); foreach (var (name, value) in new[] { ("m_SoftShadowsSupported", 1), ("m_SoftShadowQuality", 2), ("m_OpaqueDownsampling", 0), ("m_AdditionalLightsRenderingMode", 0) }) { var p = o.FindProperty(name); if (p == null) { Debug.LogWarning("URP has no " + name); continue; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value > 0; else p.intValue = value; } o.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipe; for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; QualitySettings.lodBias = 2; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; }
            // The water looks at the depth of what lies under it, so that has to be ready before the water is drawn. Newer versions of URP copy it only afterward unless told so.
            renderer.copyDepthMode = CopyDepthMode.AfterOpaques; EditorUtility.SetDirty(pipe); EditorUtility.SetDirty(renderer); AssetDatabase.SaveAssets();

            var kit = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Fishing.EditorTools.KitMaker")).FirstOrDefault(t => t != null); if (kit != null && Directory.Exists("Assets/External")) kit.GetMethod("Make").Invoke(null, null); else Debug.LogWarning("BUILD without the downloaded scenery");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(scene, Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; AssetDatabase.SaveAssets(); Debug.Log("BUILD prepared");
        }

        static void Set(string file, string name, int value)
        {
            var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(file)[0]); var p = o.FindProperty(name); if (p == null) { Debug.LogWarning(file + " has no " + name); return; }
            p.intValue = value; o.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Linux() => Make(BuildTarget.StandaloneLinux64, "build/Linux/CedarHollow.x86_64");
        public static void Windows() => Make(BuildTarget.StandaloneWindows64, "build/Windows/CedarHollow.exe");

        static void Make(BuildTarget target, string to)
        {
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = to, target = target, options = BuildOptions.CompressWithLz4 }); Debug.Log($"BUILD {r.summary.result}, {r.summary.totalSize / 1000000} MB, {r.summary.totalErrors} errors");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
