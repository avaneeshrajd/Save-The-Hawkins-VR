using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Quest APK to Builds/ from the enabled scenes in Build Settings.
/// Command line: -batchmode -quit -buildTarget Android -executeMethod VecnaCurseQuestBuild.BuildFromCommandLine
/// The build is a release build, so frame times measured on the headset are representative.
/// </summary>
public static class VecnaCurseQuestBuild
{
    const string ApkPath = "Builds/HawkinsUpsideDown.apk";

    public static void BuildFromCommandLine()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        });

        BuildSummary summary = report.summary;
        Debug.Log($"[QuestBuild] {summary.result}, errors {summary.totalErrors}, warnings {summary.totalWarnings}, size {summary.totalSize}, time {summary.totalTime}");
        if (summary.result != BuildResult.Succeeded)
            throw new Exception("[QuestBuild] Build failed: " + summary.result);
    }
}
