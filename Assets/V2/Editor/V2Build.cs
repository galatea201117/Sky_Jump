using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace V2.EditorTools
{
    public static class V2Build
    {
        static void AddEventSystem()
        {
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));
        }

        static void FixCloudResources()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/CloudClimb/Resources" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null)
                {
                    continue;
                }

                imp.textureType = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                if (path.Contains("Menu"))
                {
                    imp.maxTextureSize = 4096;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.alphaIsTransparency = true;
                }
                imp.SaveAndReimport();
            }
        }

        [MenuItem("V2/Build Windows x64")]
        public static void Build()
        {
            FixCloudResources();

            var shell = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Shell").AddComponent<ShellUI>();
            var shellCam = new GameObject("Main Camera");
            shellCam.tag = "MainCamera";
            var cam = shellCam.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.07f, .12f, .16f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            shellCam.AddComponent<AudioListener>();
            AddEventSystem();
            EditorSceneManager.SaveScene(shell, "Assets/Scenes/Shell.unity");

            var climb = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("CloudClimb").AddComponent<CloudClimb.ClimbGame>();
            AddEventSystem();
            EditorSceneManager.SaveScene(climb, "Assets/Scenes/Climb.unity");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Shell.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Climb.unity", true),
            };

            var report = BuildPipeline.BuildPlayer(
                EditorBuildSettings.scenes, "Builds/SkyJumpV2.0.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);

            Debug.Log("V2 build: " + report.summary.result + " / " + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception("V2 build failed: " + report.summary.result);
            }
        }
    }
}
