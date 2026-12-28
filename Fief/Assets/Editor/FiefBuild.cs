using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FiefBuild
{
    const string ScenePath = "Assets/Scenes/Riverbend.unity";

    // This project owns only its .codex/config.toml, not the user's other MCP clients.
    [InitializeOnLoadMethod]
    static void KeepClientConfigsLocal()
    {
        SessionState.SetBool(MCPForUnity.Editor.Services.StartupConfigRewrite.SESSION_GUARD_KEY, true);
    }

    [MenuItem("Tools/Fief/Connect local Codex (stdio)")]
    public static void Connect()
    {
        MCPForUnity.Editor.McpCiBoot.StartStdioForCi();
        Debug.Log("FIEF_MCP_READY");
    }

    // Only the headless verification process uses this lifetime guard.
    public static void Probe()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        Connect();
        double until = EditorApplication.timeSinceStartup + 360;
        EditorApplication.update += () => {
            if (File.Exists("Temp/EndFiefProbe")) EditorApplication.Exit(0);
            else if (EditorApplication.timeSinceStartup > until) EditorApplication.Exit(2);
        };
    }

    public static void Prepare()
    {
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(23,33,33,255);
            camera.orthographic = true;
            new GameObject("Riverbend", typeof(Fief.Riverbend));
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Scene not saved");
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "Riverbend";
        PlayerSettings.productName = "封地之上";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 810;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        foreach (string art in new[] {"Manor", "Valley"})
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/" + art + ".png");
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.mipmapEnabled = false;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Fief/Build Windows demo")]
    public static void Windows()
    {
        DomainChecks.Run();
        ChapterChecks.Run();
        Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {ScenePath}, target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/Win64/Fief.exe", options = BuildOptions.None
        });
        Debug.Log($"FIEF_WINDOWS {report.summary.result}: {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
    }
}
