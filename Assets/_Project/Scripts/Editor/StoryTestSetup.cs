#if UNITY_EDITOR
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DebugOverlay = TheLastCall.Core.DebugOverlay;

namespace TheLastCall.EditorTools
{
    public static class StoryTestSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Controller.unity";
        private const string ItemsFolder = "Assets/_Project/Data/Items";
        private const string KeyAssetPath = ItemsFolder + "/Item_TestKey.asset";
        private const string TestObjectPrefix = "StoryTest_";

        [MenuItem("TheLastCall/Add Story Test Objects")]
        public static void AddStoryTestObjects()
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

            RemovePreviousTestObjects(scene);
            EnsurePlayerComponents(player, mainCamera.transform);

            ItemData keyItem = GetOrCreateTestKeyAsset();
            CreateCabinetWithDrawerAndKey(keyItem);
            CreateTableWithNote();
            WireLockedDoor(scene, keyItem);
            ConfigureDarkRoomLighting();

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
            {
                Debug.Log("Story test objects added");
            }
            else
            {
                Debug.LogError($"Failed to save scene '{ScenePath}'.");
            }
        }

        private static void EnsurePlayerComponents(GameObject player, Transform cameraTransform)
        {
            if (player.GetComponent<Inventory>() == null)
            {
                player.AddComponent<Inventory>();
            }

            if (player.GetComponent<NoteReaderUI>() == null)
            {
                player.AddComponent<NoteReaderUI>();
            }

            if (player.GetComponent<DebugOverlay>() == null)
            {
                player.AddComponent<DebugOverlay>();
            }

            Flashlight flashlight = player.GetComponent<Flashlight>();
            if (flashlight == null)
            {
                flashlight = player.AddComponent<Flashlight>();
            }

            SerializedObject serializedFlashlight = new SerializedObject(flashlight);
            SerializedProperty lightParentProp = serializedFlashlight.FindProperty("lightParent");
            if (lightParentProp != null)
            {
                lightParentProp.objectReferenceValue = cameraTransform;
                serializedFlashlight.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError($"Could not find serialized field 'lightParent' on {nameof(Flashlight)}.");
            }
        }

        private static ItemData GetOrCreateTestKeyAsset()
        {
            ItemData existing = AssetDatabase.LoadAssetAtPath<ItemData>(KeyAssetPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolderExists(ItemsFolder);

            ItemData keyItem = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject serializedItem = new SerializedObject(keyItem);
            serializedItem.FindProperty("id").stringValue = "test_key";
            serializedItem.FindProperty("displayName").stringValue = "Old Key";
            serializedItem.FindProperty("description").stringValue = "[PLACEHOLDER] Description for the test key.";
            serializedItem.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(keyItem, KeyAssetPath);
            AssetDatabase.SaveAssets();

            return keyItem;
        }

        private static void CreateCabinetWithDrawerAndKey(ItemData keyItem)
        {
            GameObject cabinet = new GameObject(TestObjectPrefix + "Cabinet");
            cabinet.transform.position = new Vector3(-2.0f, 0.0f, 1.8f);
            // Rotate so local +Z points toward -Z (the player's starting side).
            cabinet.transform.rotation = Quaternion.Euler(0.0f, 180.0f, 0.0f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "CabinetBody";
            body.transform.SetParent(cabinet.transform, false);
            body.transform.localPosition = new Vector3(0.0f, 0.425f, 0.0f);
            body.transform.localScale = new Vector3(0.9f, 0.85f, 0.6f);

            GameObject drawerRoot = new GameObject("Drawer");
            drawerRoot.transform.SetParent(cabinet.transform, false);
            drawerRoot.transform.localPosition = new Vector3(0.0f, 0.72f, 0.3f);

            GameObject drawerSlide = new GameObject("DrawerSlide");
            drawerSlide.transform.SetParent(drawerRoot.transform, false);
            drawerSlide.transform.localPosition = Vector3.zero;

            GameObject drawerFront = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drawerFront.name = "DrawerFront";
            drawerFront.transform.SetParent(drawerSlide.transform, false);
            drawerFront.transform.localPosition = new Vector3(0.0f, 0.0f, 0.04f);
            drawerFront.transform.localScale = new Vector3(0.76f, 0.14f, 0.08f);

            GameObject drawerTray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drawerTray.name = "DrawerTray";
            drawerTray.transform.SetParent(drawerSlide.transform, false);
            drawerTray.transform.localPosition = new Vector3(0.0f, -0.09f, -0.18f);
            drawerTray.transform.localScale = new Vector3(0.7f, 0.04f, 0.36f);

            GameObject keyObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            keyObject.name = "Item_TestKey_Pickup";
            keyObject.transform.SetParent(drawerSlide.transform, false);
            keyObject.transform.localPosition = new Vector3(0.0f, -0.02f, -0.14f);
            keyObject.transform.localScale = new Vector3(0.12f, 0.08f, 0.24f);

            Pickup pickup = keyObject.AddComponent<Pickup>();
            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("item").objectReferenceValue = keyItem;
            serializedPickup.FindProperty("flagToSet").stringValue = StoryFlags.KeyFound;
            serializedPickup.ApplyModifiedPropertiesWithoutUndo();

            Drawer drawer = drawerRoot.AddComponent<Drawer>();
            SerializedObject serializedDrawer = new SerializedObject(drawer);
            serializedDrawer.FindProperty("slidingPart").objectReferenceValue = drawerSlide.transform;
            serializedDrawer.FindProperty("openOffset").vector3Value = new Vector3(0.0f, 0.0f, 0.42f);
            serializedDrawer.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateTableWithNote()
        {
            GameObject table = new GameObject(TestObjectPrefix + "Table");
            table.transform.position = new Vector3(1.9f, 0.0f, 1.9f);
            table.transform.rotation = Quaternion.identity;

            GameObject tableTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableTop.name = "TableBody";
            tableTop.transform.SetParent(table.transform, false);
            tableTop.transform.localPosition = new Vector3(0.0f, 0.4f, 0.0f);
            tableTop.transform.localScale = new Vector3(1.0f, 0.8f, 0.7f);

            GameObject noteObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            noteObject.name = "ReadableNote";
            noteObject.transform.SetParent(table.transform, false);
            noteObject.transform.localPosition = new Vector3(0.0f, 0.815f, 0.0f);
            noteObject.transform.localScale = new Vector3(0.26f, 0.03f, 0.34f);

            ReadableNote note = noteObject.AddComponent<ReadableNote>();
            SerializedObject serializedNote = new SerializedObject(note);
            serializedNote.FindProperty("title").stringValue = "[PLACEHOLDER] Test Note";
            serializedNote.FindProperty("body").stringValue =
                "[PLACEHOLDER] Replace this with real story text later. Opening this note sets the test flag.";
            serializedNote.FindProperty("flagToSet").stringValue = StoryFlags.NoteRead_Test;
            serializedNote.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireLockedDoor(Scene scene, ItemData keyItem)
        {
            GameObject lockedDoorway = FindRootObjectByName(scene, "InteractionTest_LockedDoorway");
            if (lockedDoorway == null)
            {
                Debug.LogWarning("Could not find 'InteractionTest_LockedDoorway'. Run 'TheLastCall/Add Interaction Test Objects' first to wire the locked door.");
                return;
            }

            Door lockedDoor = lockedDoorway.GetComponentInChildren<Door>(true);
            if (lockedDoor == null)
            {
                Debug.LogWarning($"Could not find a {nameof(Door)} component under 'InteractionTest_LockedDoorway'.");
                return;
            }

            SerializedObject serializedDoor = new SerializedObject(lockedDoor);
            serializedDoor.FindProperty("requiredItem").objectReferenceValue = keyItem;
            serializedDoor.FindProperty("unlockFlag").stringValue = StoryFlags.DoorUnlocked_Test;
            serializedDoor.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureDarkRoomLighting()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    lights[i].intensity = 0.05f;
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.04f, 1.0f);

            GameObject roomLightObj = new GameObject(TestObjectPrefix + "RoomLight");
            roomLightObj.transform.position = new Vector3(0.0f, 2.8f, 2.2f);

            Light roomLight = roomLightObj.AddComponent<Light>();
            roomLight.type = LightType.Point;
            roomLight.range = 14.0f;
            roomLight.intensity = 1.5f;
            roomLight.color = new Color(1.0f, 0.85f, 0.68f, 1.0f);
            roomLight.shadows = LightShadows.None;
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
