using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FiefBuild
{
    const string ScenePath = "Assets/Scenes/Riverbend.unity";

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
        BindGrove();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "Riverbend";
        PlayerSettings.productName = "封地之上";
        // 版本号由 Project Settings → Player → Version 统一管理，构建时不覆盖。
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

    // Author explicit scene references. No Resources search, additive preview
    // scene, second camera, or fallback screenshot in the normal player.
    static void BindGrove()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
        bool opened=!scene.isLoaded;
        if(opened) scene=EditorSceneManager.OpenScene(ScenePath,
            Application.isBatchMode ? OpenSceneMode.Single : OpenSceneMode.Additive);
        try
        {
            if(scene.isDirty) throw new Exception("Save pending edits in Riverbend before building.");
            var objects=scene.GetRootGameObjects();
            var controller=objects.Select(o=>o.GetComponent<Fief.Riverbend>()).Single(c=>c);
            if(controller.grove && controller.grove.integrated && controller.grove.canopyTemplate && controller.grove.canopyTemplate.enableInstancing && controller.grove.art.Length==ManorStudyBuilder.GameArtCount &&
               controller.grove.art.All(a=>a) && controller.grove.lens && controller.grove.surface && controller.grove.hearth) return;
            var camera=objects.Select(o=>o.GetComponent<Camera>()).Single(c=>c && c.CompareTag("MainCamera"));
            if(!controller.grove){
                var landscape=new GameObject("Riverbend • living landscape");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(landscape,scene);
                controller.grove=landscape.AddComponent<Fief.ManorStudy>();
            }
            ManorStudyBuilder.Configure(controller.grove,camera,true,true);
            const string leaves="Assets/Manor3D/Art/Fine/Vale/Crowns.mat";
            var template=AssetDatabase.LoadAssetAtPath<Material>(leaves);
            if(!template){
                template=new Material(controller.grove.surface){enableInstancing=true};
                AssetDatabase.CreateAsset(template,leaves);
            }
            if(!template.enableInstancing || template.shader!=controller.grove.surface)
                throw new Exception("Incorrect forest material or instancing disabled");
            controller.grove.canopyTemplate=template;
            controller.grove.integrated=true;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Cannot bind manor scene");
        }
        finally { if(opened && !Application.isBatchMode) EditorSceneManager.CloseScene(scene,true); }
    }

    [MenuItem("Tools/Fief/Build Windows demo")]
    public static void Windows()
    {
        DomainChecks.Run();
        ChapterChecks.Run();
        FrontierChecks.Run();
        ResearchChecks.Run();
        AideChecks.Run();
        SaveChecks.Run();
        TitleChecks.Run();
        WorldChecks.Run();
        JamChecks.Run();
        Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {ScenePath}, target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/Win64/Fief.exe", options = BuildOptions.None
        });
        Debug.Log($"FIEF_WINDOWS {report.summary.result}: {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
    }
}
