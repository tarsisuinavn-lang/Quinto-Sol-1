using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class QuintoSolAlphaBuild
{
    [MenuItem("Quinto Sol/Build Alpha Windows x64")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Stop Play Mode before building."); return; }
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) { Debug.LogError("Add the MainMenu scene to the active build profile first."); return; }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)) { Debug.LogError("Install Windows Build Support in Unity Hub."); return; }
        string folder = EditorUtility.SaveFolderPanel("Select an empty output folder for Quinto Sol Alpha", "", "QuintoSol-Alpha-0.1.0");
        if (string.IsNullOrEmpty(folder)) return;
        if (Directory.EnumerateFileSystemEntries(folder).Any()) { Debug.LogError("Choose an empty output folder to avoid overwriting files."); return; }
        var options = new BuildPlayerOptions { scenes = scenes, locationPathName = Path.Combine(folder, "Quinto Sol.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded) { Debug.Log("Quinto Sol Alpha build completed: " + folder); EditorUtility.RevealInFinder(folder); }
        else Debug.LogError("Alpha build failed: " + report.summary.result);
    }
}
