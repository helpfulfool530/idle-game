using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Entry point for CI (GameCI buildMethod). Builds WebGL with settings that work on GitHub Pages.
/// </summary>
public static class BuildScript
{
    public static void BuildWebGL()
    {
        // Fixed path so the workflow's Pages upload step always finds it.
        const string outPath = "build/WebGL/WebGL";

        // GitHub Pages can't send Content-Encoding headers, so ship uncompressed files.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.productName = "Liber Silvae";
        PlayerSettings.WebGL.template = "PROJECT:Manuscript";
        PlayerSettings.SplashScreen.show = false;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        Debug.Log($"Build result: {report.summary.result}, size {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
