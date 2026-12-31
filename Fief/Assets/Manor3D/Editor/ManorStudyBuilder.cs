using System;
using System.Linq;
using Fief;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ManorStudyBuilder
{
    const string Study="Assets/Manor3D/RiverbendStudy.unity";
    const string Fine="Assets/Manor3D/RiverbendFine.unity";

    [MenuItem("Tools/Fief/Build separate 3D study")]
    public static void Windows() => Build(Study,"Builds/Manor3D/Riverbend3D.exe");

    [MenuItem("Tools/Fief/Build detailed 3D study")]
    public static void Detailed() => Build(Fine,"Builds/ManorFine/RiverbendFine.exe");

    static void Build(string scene,string output)
    {
        if (!System.IO.File.Exists(scene)) Compose(scene);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[] { scene },
            locationPathName=output,
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None
        });
        Debug.Log($"FIEF_ORCHARD {report.summary.result} {report.summary.totalSize} bytes {report.summary.totalErrors} errors");
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Manor study build failed");
    }

    internal const int GameArtCount=78 - 3*2 + 18*2;
    internal static void Configure(ManorStudy study,Camera camera,bool fine,bool game=false)
    {
        study.lens=camera;
        study.detailed=fine;
        study.surface=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Manor3D/Art/Dale.shader");
        if(study.detailed)
            study.hearth=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Manor3D/Art/Hearth.shader");
        study.art=AssetDatabase.FindAssets("",new[]{"Assets/Manor3D/Art"})
            .Select(AssetDatabase.GUIDToAssetPath)
            // The independent studies still need B04–B06 but not the game's tier set.
            .Where(p=>game ? !IsStudyBuilding(p) : !p.Contains("/Art/Fine/Vale/") && !p.Contains("/Art/Fine/Tiers/"))
            .Where(p=>study.detailed || !p.Contains("/Art/Fine/")).OrderBy(p=>p,StringComparer.Ordinal)
            .Select(AssetDatabase.LoadMainAssetAtPath).Where(a=>a is Texture2D || a is TextAsset).ToArray();
        if(study.art.Length!=(game?GameArtCount:study.detailed?49:37) || !study.surface || (study.detailed && !study.hearth))
            throw new Exception("Check models, stone meshes, colour textures and shader");
    }

    static bool IsStudyBuilding(string path) =>
        System.IO.Path.GetFileNameWithoutExtension(path) is "B04" or "B05" or "B06" or
            "B04_Color" or "B05_Color" or "B06_Color";

    static void Compose(string path)
    {
        var prev=EditorSceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);
        try
        {
            var camera=new GameObject("Survey camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.orthographic=true;
            var study=new GameObject("Bend of the river").AddComponent<ManorStudy>();
            Configure(study,camera,path==Fine);
            if(!EditorSceneManager.SaveScene(scene,path)) throw new Exception("Cannot save study");
        }
        finally
        {
            if (prev.IsValid() && prev.isLoaded) EditorSceneManager.SetActiveScene(prev);
            if(!Application.isBatchMode) EditorSceneManager.CloseScene(scene,true);
        }
    }
}


