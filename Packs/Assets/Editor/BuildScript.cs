using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Entry points for CI and Tools/local/build.sh: the page for browsers, with settings that work on GitHub Pages, and the programs for Windows and Linux.</summary>
public static class BuildScript
{
    public static void BuildWebGL()
    {
        // GitHub Pages can't send Content-Encoding headers, so ship uncompressed files.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.companyName = "Liber Seminum";
        PlayerSettings.WebGL.template = "PROJECT:Manuscript";
        Build(BuildTarget.WebGL, "build/WebGL/WebGL");
    }

    public static void BuildWindows() => BuildProgram(BuildTarget.StandaloneWindows64, "build/Windows/Liber Seminum/Liber Seminum.exe");
    public static void BuildLinux() => BuildProgram(BuildTarget.StandaloneLinux64, "build/Linux/Liber Seminum/LiberSeminum.x86_64");

    static void BuildProgram(BuildTarget target, string path)
    {
        // Both names are part of the folder the books are saved in, so they can't change once the game is sold.
        PlayerSettings.companyName = "Knobcone Studios";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.knobconestudios.liberseminum");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.forceSingleInstance = true;
        // The title page shows this as the revision. Tools/local/build.sh and the workflow write the file.
        PlayerSettings.bundleVersion = File.Exists("revision.txt") ? File.ReadAllText("revision.txt").Trim() : "0";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/icon.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Select(s => icon).ToArray(), IconKind.Application);
        Build(target, path);

        string licences = Path.Combine(Path.GetDirectoryName(path), "Licences");
        Directory.CreateDirectory(licences);
        foreach (var text in Directory.GetFiles("Assets/Resources/Fonts", "*-OFL.txt")) File.Copy(text, Path.Combine(licences, Path.GetFileName(text)), true);
    }

    static void Build(BuildTarget target, string path)
    {
        PlayerSettings.runInBackground = true;
        PlayerSettings.productName = "Liber Seminum";
        PlayerSettings.SplashScreen.show = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target = target,
            options = BuildOptions.None,
        });
        Debug.Log($"Build result: {report.summary.result}, size {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
