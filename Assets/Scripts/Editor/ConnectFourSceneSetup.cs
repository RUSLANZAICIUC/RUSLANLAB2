using ConnectFour.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ConnectFour.Editor
{
    /// <summary>
    /// Ensures SampleScene has the ConnectFourGameController wired up and configured cleanly.
    /// </summary>
    public static class ConnectFourSceneSetup
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Connect Four/Setup SampleScene")]
        public static void SetupSampleScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // Configure Main Camera for clean minimalist 2D background
            Camera mainCam = Object.FindAnyObjectByType<Camera>();
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                if (ColorUtility.TryParseHtmlString("#F3F1EC", out Color bgColor))
                {
                    mainCam.backgroundColor = bgColor;
                }

                mainCam.orthographic = true;
            }

            // Ensure ConnectFourGame object exists
            ConnectFourGameController existing = Object.FindAnyObjectByType<ConnectFourGameController>();
            if (existing == null)
            {
                var go = new GameObject("ConnectFourGame");
                go.AddComponent<ConnectFourGameController>();
                Undo.RegisterCreatedObjectUndo(go, "Create ConnectFourGame");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ConnectFour] SampleScene configured and saved successfully.");
        }
    }
}
