using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Entry point for CI and Tools/local/build.sh. Builds WebGL with settings that work on GitHub Pages.</summary>
public static class BuildScript
{
    public static void BuildWebGL()
    {
        // GitHub Pages can't send Content-Encoding headers, so ship uncompressed files.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.companyName = "Liber Seminum";
        PlayerSettings.productName = "Liber Seminum";
        PlayerSettings.WebGL.template = "PROJECT:Manuscript";
        PlayerSettings.SplashScreen.show = false;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "build/WebGL/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });
        Debug.Log($"Build result: {report.summary.result}, size {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
