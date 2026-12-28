using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace MonkeyHammer.EditorTools
{
    /// <summary>Makes the web build in Builds/Web. Tools/publish-web.sh puts it on GitHub Pages.</summary>
    public static class WebBuild
    {
        const string Output = "Builds/Web";

        [MenuItem("Game/Build Web (quick)")]
        public static void Quick() => Build(WasmCodeOptimization.BuildTimes);

        [MenuItem("Game/Build Web (release, slow)")]
        public static void Release() => Build(WasmCodeOptimization.DiskSizeLTO);

        static void Build(WasmCodeOptimization optimization)
        {
            // GitHub Pages can't send Content-Encoding, so the loader has to be able to unpack the files itself.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Kept per machine in Library, so it has to be set for every build.
            UserBuildSettings.codeOptimization = optimization;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new BuildFailedException("No scenes in the build list.");

            // New names for new content, so browsers never mix files from two builds.
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            if (Directory.Exists(Output + "/Build")) Directory.Delete(Output + "/Build", true);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Web build {report.summary.result}, {report.summary.totalErrors} errors.");

            long bytes = new DirectoryInfo(Output).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            Debug.Log($"Web build done: {bytes / 1048576f:0.0} MB in {report.summary.totalTime:mm\\:ss}, {optimization}");
        }
    }
}
