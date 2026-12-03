using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebPortfolioBuilder
{
    [MenuItem("Tools/Time Travel/Build Web Portfolio")]
    public static void Build()
    {
        const string output = "Builds/Web Portfolio";
        Directory.CreateDirectory(output);

        WebGLCompressionFormat compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // Let static hosts serve the build without custom compression headers.
            PlayerSettings.WebGL.decompressionFallback = true;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScenePlayMode.ScenePath },
                locationPathName = output,
                target = BuildTarget.WebGL
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Web portfolio build {report.summary.result}.");
            }

            Debug.Log($"Web portfolio build succeeded: {Path.GetFullPath(output)}");
        }
        finally
        {
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.compressionFormat = compression;
        }
    }
}
