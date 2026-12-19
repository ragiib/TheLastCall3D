#if UNITY_EDITOR
using TheLastCall.Audio;
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EventType = TheLastCall.Core.EventType;

namespace TheLastCall.EditorTools
{
    public static class AtmosphereTestSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Controller.unity";
        private const string TestObjectPrefix = "AtmosTest_";

        [MenuItem("TheLastCall/Add Atmosphere Test Objects")]
        public static void AddAtmosphereTestObjects()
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

            RemovePreviousTestObjects(scene);

            if (player.GetComponent<FootstepSystem>() == null)
            {
                player.AddComponent<FootstepSystem>();
            }

            GameObject systemsObject = new GameObject(TestObjectPrefix + "Systems");
            systemsObject.AddComponent<WeatherSystem>();
            systemsObject.AddComponent<EventDirector>();

            Vector3 playerStart = player.transform.position;
            Vector3 unlockedDoorwayPos = GetObjectPositionOrDefault(scene, "InteractionTest_UnlockedDoorway", new Vector3(0.0f, 0.0f, 4.0f));
            Vector3 cabinetPos = GetObjectPositionOrDefault(scene, "StoryTest_Cabinet", new Vector3(-2.0f, 0.0f, 1.8f));

            Door entranceDoor = CreateEntranceDoorway(playerStart);
            Transform lampTransform = CreateVisibleLamp();

            CreateDoorSlamTrigger(playerStart, unlockedDoorwayPos, entranceDoor.transform);
            CreateLightsFlickerTrigger(lampTransform);
            CreateUpstairsFootstepsTrigger(unlockedDoorwayPos);
            CreateSuddenSilenceTrigger(cabinetPos);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
            {
                Debug.Log("Atmosphere test objects added");
            }
            else
            {
                Debug.LogError($"Failed to save scene '{ScenePath}'.");
            }
        }

        private static Door CreateEntranceDoorway(Vector3 playerStart)
        {
            const float openingWidth = 1.0f;
            const float openingHeight = 2.0f;
            const float wallHeight = 3.0f;
            const float wallThickness = 0.2f;
            const float doorThickness = 0.1f;
            const float sideWallWidth = 2.0f;

            Vector3 entrancePos = new Vector3(playerStart.x, 0.0f, playerStart.z - 2.5f);
            GameObject root = new GameObject(TestObjectPrefix + "EntranceDoorway");
            root.transform.SetPositionAndRotation(entrancePos, Quaternion.identity);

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
            serializedDoor.FindProperty("startOpen").boolValue = true;
            serializedDoor.ApplyModifiedPropertiesWithoutUndo();

            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "DoorPanel";
            panel.transform.SetParent(hinge.transform, false);
            panel.transform.localPosition = new Vector3(openingWidth * 0.5f, openingHeight * 0.5f, 0.0f);
            panel.transform.localRotation = Quaternion.identity;
            panel.transform.localScale = new Vector3(openingWidth, openingHeight, doorThickness);

            return door;
        }

        private static Transform CreateVisibleLamp()
        {
            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = TestObjectPrefix + "Lamp";
            lamp.transform.position = new Vector3(0.0f, 2.75f, 2.3f);
            lamp.transform.localScale = new Vector3(0.35f, 0.2f, 0.35f);

            Collider lampCollider = lamp.GetComponent<Collider>();
            if (lampCollider != null)
            {
                Object.DestroyImmediate(lampCollider);
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader != null)
            {
                Material lampMat = new Material(litShader)
                {
                    name = "AtmosTest_LampMat"
                };
                Color warmColor = new Color(1.0f, 0.86f, 0.58f, 1.0f);
                lampMat.SetColor("_BaseColor", warmColor);
                lampMat.EnableKeyword("_EMISSION");
                lampMat.SetColor("_EmissionColor", warmColor * 3.0f);
                lamp.GetComponent<Renderer>().sharedMaterial = lampMat;
            }

            Light pointLight = lamp.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = 8.0f;
            pointLight.intensity = 10.0f;
            pointLight.color = new Color(1.0f, 0.86f, 0.58f, 1.0f);
            pointLight.shadows = LightShadows.None;

            return lamp.transform;
        }

        private static void CreateDoorSlamTrigger(Vector3 playerStart, Vector3 unlockedDoorwayPos, Transform entranceDoor)
        {
            // Centered ~2 m in front of player start, clear of both start and the doorway wall.
            float z = Mathf.Min(playerStart.z + 2.0f, unlockedDoorwayPos.z - 1.9f);
            Vector3 position = new Vector3(playerStart.x, 1.5f, z);
            Vector3 size = new Vector3(4.0f, 3.0f, 2.0f);

            CreateTriggerVolume(
                TestObjectPrefix + "Trigger_DoorSlam",
                position,
                size,
                EventType.DoorSlam,
                entranceDoor,
                once: true,
                requiredFlag: string.Empty,
                setFlag: StoryFlags.FrontDoorSlammed,
                delay: 0.4f);
        }

        private static void CreateLightsFlickerTrigger(Transform lampTransform)
        {
            // Open middle-right area of the room, clear of the other triggers and doorways.
            Vector3 position = new Vector3(4.5f, 1.5f, 2.2f);
            Vector3 size = new Vector3(4.0f, 3.0f, 3.0f);

            CreateTriggerVolume(
                TestObjectPrefix + "Trigger_LightsFlicker",
                position,
                size,
                EventType.LightsFlicker,
                lampTransform,
                once: true,
                requiredFlag: string.Empty,
                setFlag: string.Empty,
                delay: 0.0f);
        }

        private static void CreateUpstairsFootstepsTrigger(Vector3 unlockedDoorwayPos)
        {
            GameObject footstepSource = new GameObject(TestObjectPrefix + "FootstepSource");
            footstepSource.transform.position = new Vector3(unlockedDoorwayPos.x, 4.0f, unlockedDoorwayPos.z + 3.0f);

            // Directly in front of the unlocked doorway on the player's side of the wall.
            Vector3 position = new Vector3(unlockedDoorwayPos.x, 1.5f, unlockedDoorwayPos.z - 1.0f);
            Vector3 size = new Vector3(4.0f, 3.0f, 1.6f);

            CreateTriggerVolume(
                TestObjectPrefix + "Trigger_UpstairsFootsteps",
                position,
                size,
                EventType.UpstairsFootsteps,
                footstepSource.transform,
                once: true,
                requiredFlag: StoryFlags.FrontDoorSlammed,
                setFlag: string.Empty,
                delay: 0.0f);
        }

        private static void CreateSuddenSilenceTrigger(Vector3 cabinetPos)
        {
            // Directly in front of the cabinet's front face (cabinet faces -Z).
            Vector3 position = new Vector3(cabinetPos.x - 0.6f, 1.5f, cabinetPos.z - 1.4f);
            Vector3 size = new Vector3(3.6f, 3.0f, 2.4f);

            CreateTriggerVolume(
                TestObjectPrefix + "Trigger_SuddenSilence",
                position,
                size,
                EventType.SuddenSilence,
                null,
                once: true,
                requiredFlag: string.Empty,
                setFlag: StoryFlags.EventSilencePlayed,
                delay: 0.0f);
        }

        private static void CreateTriggerVolume(
            string name,
            Vector3 position,
            Vector3 size,
            EventType eventType,
            Transform target,
            bool once,
            string requiredFlag,
            string setFlag,
            float delay)
        {
            GameObject triggerObject = new GameObject(name);
            triggerObject.transform.position = position;

            BoxCollider box = triggerObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            EventTriggerVolume trigger = triggerObject.AddComponent<EventTriggerVolume>();
            SerializedObject serializedTrigger = new SerializedObject(trigger);
            serializedTrigger.FindProperty("eventType").enumValueIndex = (int)eventType;
            serializedTrigger.FindProperty("target").objectReferenceValue = target;
            serializedTrigger.FindProperty("once").boolValue = once;
            serializedTrigger.FindProperty("requiredFlag").stringValue = requiredFlag;
            serializedTrigger.FindProperty("setFlag").stringValue = setFlag;
            serializedTrigger.FindProperty("delay").floatValue = delay;
            serializedTrigger.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log($"[AtmosphereTestSetup] Placed {name} at {position} with size {size}");
        }

        private static Vector3 GetObjectPositionOrDefault(Scene scene, string objectName, Vector3 fallback)
        {
            GameObject found = FindRootObjectByName(scene, objectName);
            return found != null ? found.transform.position : fallback;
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
    }
}
#endif
