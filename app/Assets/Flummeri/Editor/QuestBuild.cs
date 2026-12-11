using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Flummeri.Editor
{
    /// <summary>
    /// Builds the Quest APK from the scenes in the build settings. Batch mode:
    /// <c>-executeMethod Flummeri.Editor.QuestBuild.Development</c>.
    /// Exits non-zero on failure so scripts and CI can tell.
    /// </summary>
    public static class QuestBuild
    {
        public const string OutputPath = "Builds/Android/flummeri.apk";

        [MenuItem("FLUMMERI/Build development APK")]
        public static void Development() => Build(BuildOptions.Development);

        static void Build(BuildOptions options)
        {
            QuestProjectSetup.Apply();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("No scenes are enabled in the build settings.");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options,
            });

            var summary = report.summary;
            Debug.Log($"[FLUMMERI] Build {summary.result}: {summary.outputPath} ({summary.totalSize / 1048576} MB, {summary.totalErrors} errors)");
            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
