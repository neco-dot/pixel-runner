using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// 可用 Unity 菜单「Pixel Runner」或命令行 -executeMethod 调用：
//   BuildTargets.BuildWindows / BuildMac / BuildWebGL
// 输出目录由环境变量 PIXEL_RUNNER_OUT 指定（不设置时写到工程父目录的 Build / docs）。
public static class BuildTargets
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static string GetOutDir(string fallback)
    {
        string dir = Environment.GetEnvironmentVariable("PIXEL_RUNNER_OUT");
        if (string.IsNullOrEmpty(dir))
            dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", fallback));
        Directory.CreateDirectory(dir);
        return dir;
    }

    static void ApplyBranding()
    {
        PlayerSettings.productName = "Pixel Runner";
        PlayerSettings.companyName = "neco-dot";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
    }

    static void Report(string label, BuildReport report)
    {
        Debug.Log("BUILD_RESULT " + label + " " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception(label + " build failed: " + report.summary.result);
    }

    [MenuItem("Pixel Runner/Build Windows x64")]
    public static void BuildWindows()
    {
        ApplyBranding();
        string outDir = GetOutDir("Build/Windows");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(outDir, "PixelRunner.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        Report("WINDOWS", BuildPipeline.BuildPlayer(opts));
    }

    [MenuItem("Pixel Runner/Build macOS Universal")]
    public static void BuildMac()
    {
        ApplyBranding();
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
        string outDir = GetOutDir("Build/macOS");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(outDir, "PixelRunner.app"),
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        };
        Report("MAC", BuildPipeline.BuildPlayer(opts));
    }

    [MenuItem("Pixel Runner/Build WebGL (touch controls)")]
    public static void BuildWebGL()
    {
        ApplyBranding();
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.Mono2x);
        // GitHub Pages 不会替 .br 设置 Content-Encoding，因此启用 Unity 的 JS 解压回退；
        // 仍比传输 10MB+ 的未压缩 wasm 快得多，可避免加载条长时间停在 90%。
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.linkerTarget = WebGLLinkerTarget.Wasm;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        // Safari 下 IndexedDB 数据缓存可能导致加载完成、启动画面结束后黑屏；关闭数据缓存。
        PlayerSettings.WebGL.dataCaching = false;
        string outDir = GetOutDir("docs");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        Report("WEBGL", BuildPipeline.BuildPlayer(opts));
    }
}
