#if UNITY_EDITOR
using TheLastCall.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools
{
    public static class TestSceneBuilder
    {
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/Test_Controller.unity";

        [MenuItem("TheLastCall/Build Test Controller Scene")]
        public static void BuildTestControllerScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before running this menu item.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            CreateCube("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            CreateCube("Wall_North", new Vector3(0f, 1.5f, 10f), new Vector3(20f, 3f, 0.5f));
            CreateCube("LowLedge", new Vector3(3f, 1.4f, 0f), new Vector3(2f, 0.5f, 2f));

            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1f, 0f);
            player.transform.rotation = Quaternion.identity;

            CharacterController characterController = player.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.4f;
            characterController.center = new Vector3(0f, 0.9f, 0f);

            FirstPersonController firstPersonController = player.AddComponent<FirstPersonController>();

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Could not find Main Camera in the new scene.");
                return;
            }

            mainCamera.transform.SetParent(player.transform, false);
            mainCamera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            mainCamera.transform.localRotation = Quaternion.identity;

            SerializedObject serializedController = new SerializedObject(firstPersonController);
            SerializedProperty cameraPivotProp = serializedController.FindProperty("cameraPivot");
            if (cameraPivotProp == null)
            {
                Debug.LogError($"Could not find serialized field 'cameraPivot' on {nameof(FirstPersonController)}.");
                return;
            }

            cameraPivotProp.objectReferenceValue = mainCamera.transform;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolderExists(SceneFolder);

            if (EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.Log("Test_Controller scene built");
            }
            else
            {
                Debug.LogError($"Failed to save scene to '{ScenePath}'.");
            }
        }

        private static GameObject CreateCube(string name, Vector3 position, Vector3 scale)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            return cube;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string normalized = folderPath.Replace('\\', '/');
            string[] parts = normalized.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
