using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    public static void Build()
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        string sceneDir = Path.Combine(Application.dataPath, "Scenes");
        Directory.CreateDirectory(sceneDir);
        string scenePath = Path.Combine(sceneDir, "MetaballDemo.unity");
        string relativeScene = "Assets/Scenes/MetaballDemo.unity";

        // Create a clean scene from code so the project is fully reproducible.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.055f, 0.095f, 1f);
        camera.fieldOfView = 50f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 100f;
        cameraObject.transform.position = new Vector3(0f, 0.5f, 3.4f);
        cameraObject.AddComponent<AudioListener>();

        var lightObject = new GameObject("Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.4f;
        light.color = new Color(1f, 0.96f, 0.9f);
        lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        var demoObject = new GameObject("Metaball Demo");
        demoObject.AddComponent<MetaballSystem>();
        demoObject.AddComponent<MetaballDemo>();

        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(relativeScene, true) };

        PlayerSettings.companyName = "WorkBuddy";
        PlayerSettings.productName = "MetaballDemo";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;

        string output = Path.Combine(projectRoot, "Build", "MetaballDemo.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { relativeScene },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[MetaballDemo] Build result: " + report.summary.result +
                  " | Errors: " + report.summary.totalErrors +
                  " | Output: " + Path.GetFullPath(output));
    }
}
