#if UNITY_EDITOR
using TheLastCall.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools
{
    public static class InteractionTestSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Controller.unity";
        private const string TestObjectPrefix = "InteractionTest_";

        [MenuItem("TheLastCall/Add Interaction Test Objects")]
        public static void AddInteractionTestObjects()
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

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError($"Scene not found at '{ScenePath}'. Run 'TheLastCall/Build Test Controller Scene' first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject player = FindRootObjectByName(scene, "Player");
            if (player == null)
            {
                Debug.LogError($"Could not find 'Player' in '{ScenePath}'.");
                return;
            }

            Camera mainCamera = player.GetComponentInChildren<Camera>();
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (mainCamera == null)
            {
                Debug.LogError($"Could not find Main Camera in '{ScenePath}'.");
                return;
            }

            InteractionController interactionController = player.GetComponent<InteractionController>();
            if (interactionController == null)
            {
                interactionController = player.AddComponent<InteractionController>();
            }

            SerializedObject serializedController = new SerializedObject(interactionController);
            SerializedProperty rayOriginProp = serializedController.FindProperty("rayOrigin");
            if (rayOriginProp == null)
            {
                Debug.LogError($"Could not find serialized field 'rayOrigin' on {nameof(InteractionController)}.");
                return;
            }

            rayOriginProp.objectReferenceValue = mainCamera.transform;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            RemovePreviousTestObjects(scene);

            Vector3 flatForward = new Vector3(player.transform.forward.x, 0.0f, player.transform.forward.z);
            if (flatForward.sqrMagnitude < 0.001f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();

            Vector3 flatRight = Vector3.Cross(Vector3.up, flatForward).normalized;
            Quaternion doorwayRotation = Quaternion.LookRotation(flatForward, Vector3.up);
            Vector3 floorAnchor = new Vector3(player.transform.position.x, 0.0f, player.transform.position.z);

            Vector3 unlockedPos = floorAnchor + (flatForward * 4.0f);
            CreateDoorway(TestObjectPrefix + "UnlockedDoorway", unlockedPos, doorwayRotation, sideWallWidth: 2.0f, isLocked: false);

            Vector3 lockedPos = unlockedPos - (flatRight * 4.5f);
            CreateDoorway(TestObjectPrefix + "LockedDoorway", lockedPos, doorwayRotation, sideWallWidth: 1.0f, isLocked: true);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
            {
                Debug.Log("Interaction test objects added");
            }
            else
            {
                Debug.LogError($"Failed to save scene '{ScenePath}'.");
            }
        }

        private static GameObject FindRootObjectByName(Scene scene, string targetName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == targetName)
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static void RemovePreviousTestObjects(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name.StartsWith(TestObjectPrefix))
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static void CreateDoorway(
            string rootName,
            Vector3 position,
            Quaternion rotation,
            float sideWallWidth,
            bool isLocked)
        {
            const float openingWidth = 1.0f;
            const float openingHeight = 2.0f;
            const float wallHeight = 3.0f;
            const float wallThickness = 0.2f;
            const float doorThickness = 0.1f;

            GameObject root = new GameObject(rootName);
            root.transform.SetPositionAndRotation(position, rotation);

            float sideOffsetX = (openingWidth * 0.5f) + (sideWallWidth * 0.5f);
            CreateWallCube(
                "Wall_Left",
                root.transform,
                new Vector3(-sideOffsetX, wallHeight * 0.5f, 0.0f),
                new Vector3(sideWallWidth, wallHeight, wallThickness));

            CreateWallCube(
                "Wall_Right",
                root.transform,
                new Vector3(sideOffsetX, wallHeight * 0.5f, 0.0f),
                new Vector3(sideWallWidth, wallHeight, wallThickness));

            float lintelHeight = wallHeight - openingHeight;
            CreateWallCube(
                "Wall_Lintel",
                root.transform,
                new Vector3(0.0f, openingHeight + (lintelHeight * 0.5f), 0.0f),
                new Vector3(openingWidth, lintelHeight, wallThickness));

            GameObject hinge = new GameObject("Door_Hinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localPosition = new Vector3(-openingWidth * 0.5f, 0.0f, 0.0f);
            hinge.transform.localRotation = Quaternion.identity;

            Door door = hinge.AddComponent<Door>();
            SerializedObject serializedDoor = new SerializedObject(door);
            SerializedProperty isLockedProp = serializedDoor.FindProperty("isLocked");
            if (isLockedProp != null)
            {
                isLockedProp.boolValue = isLocked;
                serializedDoor.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "DoorPanel";
            panel.transform.SetParent(hinge.transform, false);
            panel.transform.localPosition = new Vector3(openingWidth * 0.5f, openingHeight * 0.5f, 0.0f);
            panel.transform.localRotation = Quaternion.identity;
            panel.transform.localScale = new Vector3(openingWidth, openingHeight, doorThickness);
        }

        private static void CreateWallCube(string name, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = localScale;
        }
    }
}
#endif
