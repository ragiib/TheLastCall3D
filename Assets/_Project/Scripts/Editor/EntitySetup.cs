#if UNITY_EDITOR
using System.Collections.Generic;
using TheLastCall.AI;
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using TheLastCall.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheLastCall.EditorTools
{
    public static class EntitySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/House_Ch1.unity";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string NavMeshFolder = "Assets/_Project/Data/NavMesh";
        private const string NavMeshAssetPath = NavMeshFolder + "/House_NavMeshData.asset";

        private static readonly string[] CleanupPrefixes =
        {
            "Entity_",
            "Hide_",
            "Waypoint_",
            "Checkpoint_",
            "Systems_Entity"
        };

        [MenuItem("TheLastCall/Add Entity and Hiding to House")]
        public static void AddEntityAndHiding()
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
                Debug.LogError($"Scene not found at '{ScenePath}'. Run 'TheLastCall/Build House Chapter 1' first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject player = FindRootObjectByName(scene, "Player");
            if (player == null)
            {
                Debug.LogError($"Could not find 'Player' in '{ScenePath}'.");
                return;
            }

            RemovePreviousObjects(scene);

            if (player.GetComponent<HidingController>() == null)
            {
                player.AddComponent<HidingController>();
            }

            Material darkMat = LoadOrCreateMaterial("Mat_Entity_Dark", new Color(0.03f, 0.03f, 0.035f), 0.15f);
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Mat_House_Trim.mat");
            if (woodMat == null)
            {
                woodMat = LoadOrCreateMaterial("Mat_Hide_Wood", new Color(0.14f, 0.10f, 0.08f), 0.18f);
            }

            // Systems_Entity
            GameObject systems = new GameObject("Systems_Entity");
            systems.AddComponent<TensionSystem>();
            systems.AddComponent<TensionOverlay>();
            systems.AddComponent<ScreenFader>();
            CheckpointSystem checkpointSystem = systems.AddComponent<CheckpointSystem>();

            // Waypoints across ground floor (away from walls)
            Vector3[] waypointPositions =
            {
                new Vector3(-1.0f, 0.0f, 2.2f),  // Entrance hall
                new Vector3(0.6f, 0.0f, 4.0f),   // Hall north-east
                new Vector3(3.5f, 0.0f, 2.8f),   // Side hall center
                new Vector3(3.5f, 0.0f, 4.4f),   // Outside kitchen door
                new Vector3(3.5f, 0.0f, 7.0f),   // Kitchen south
                new Vector3(4.2f, 0.0f, 8.2f),   // Kitchen cabinet area
                new Vector3(-1.0f, 0.0f, 6.8f),  // Living room doorway
                new Vector3(-4.0f, 0.0f, 6.5f)   // Living room sofa area
            };

            Transform[] waypoints = new Transform[waypointPositions.Length];
            for (int i = 0; i < waypointPositions.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i:00}");
                wp.transform.position = waypointPositions[i];
                waypoints[i] = wp.transform;
            }

            // Three hiding spots (hollow cube structures with hidePoint inside & exitPoint in front)
            CreateHidingSpot("Hide_Wardrobe_LivingRoom", "Wardrobe", new Vector3(-5.25f, 0.0f, 10.1f), 180.0f, woodMat);
            CreateHidingSpot("Hide_Pantry_Kitchen", "Pantry Cupboard", new Vector3(1.5f, 0.0f, 10.1f), 180.0f, woodMat);
            CreateHidingSpot("Hide_UnderStairs_Hall", "Under-Stairs Cupboard", new Vector3(-3.2f, 0.0f, 4.4f), 90.0f, woodMat);

            // Checkpoints
            Transform hallCheckpointSpawn = CreateCheckpointZone(
                "Checkpoint_Hall",
                new Vector3(-1.0f, 1.5f, 1.5f),
                new Vector3(3.0f, 3.0f, 2.0f),
                new Vector3(-1.0f, 0.05f, 1.5f),
                string.Empty);

            CreateCheckpointZone(
                "Checkpoint_Landing",
                new Vector3(-5.0f, 4.7f, 7.2f),
                new Vector3(2.2f, 3.0f, 2.4f),
                new Vector3(-5.0f, 3.25f, 7.2f),
                StoryFlags.LandingUnlocked);

            SerializedObject soCheckpoint = new SerializedObject(checkpointSystem);
            soCheckpoint.FindProperty("autoHallCheckpoint").objectReferenceValue = hallCheckpointSpawn;
            soCheckpoint.ApplyModifiedPropertiesWithoutUndo();

            // Entity
            Vector3 entitySpawn = new Vector3(2.8f, 0.0f, 8.6f);
            GameObject entityObj = CreateEntity(entitySpawn, waypoints, darkMat);

            // Mark doors, hiding spots, and the entity itself ignored by the NavMesh bake
            MarkNavMeshIgnoredObjects(scene, entityObj);

            // Bake & persist NavMesh
            BakeAndPersistNavMesh(scene, waypoints, entityObj, entitySpawn);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
            {
                Debug.Log("Entity and hiding added");
            }
            else
            {
                Debug.LogError($"Failed to save scene '{ScenePath}'.");
            }
        }

        private static GameObject CreateEntity(Vector3 spawnPos, Transform[] waypoints, Material darkMat)
        {
            GameObject entityObj = new GameObject("Entity_Stalker");
            entityObj.transform.SetPositionAndRotation(spawnPos, Quaternion.identity);

            // Visual body: 2.1 m tall dark figure from primitives
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Entity_Body";
            body.transform.SetParent(entityObj.transform, false);
            body.transform.localPosition = new Vector3(0.0f, 0.85f, 0.0f);
            body.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = darkMat;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Entity_Head";
            head.transform.SetParent(entityObj.transform, false);
            head.transform.localPosition = new Vector3(0.0f, 1.88f, 0.0f);
            head.transform.localScale = new Vector3(0.42f, 0.44f, 0.42f);
            head.GetComponent<Renderer>().sharedMaterial = darkMat;
            Object.DestroyImmediate(head.GetComponent<Collider>());

            NavMeshAgent agent = entityObj.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.9f;
            agent.speed = 1.6f;
            agent.angularSpeed = 240.0f;
            agent.stoppingDistance = 0.2f;
            agent.acceleration = 12.0f;

            StalkerEntity stalker = entityObj.AddComponent<StalkerEntity>();
            SerializedObject so = new SerializedObject(stalker);
            so.FindProperty("activateFlag").stringValue = StoryFlags.HeardVoice;

            SerializedProperty wpProp = so.FindProperty("waypoints");
            wpProp.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++)
            {
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return entityObj;
        }

        private static void MarkNavMeshIgnoredObjects(Scene scene, GameObject entityObj)
        {
            // Ignore every Door hierarchy (panels never block or cut doorways)
            Door[] doors = Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                AddIgnoreModifier(doors[i].gameObject, affectChildren: true);
            }

            // Ignore hiding spots (doors and interiors so the entity does not path inside them)
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name.StartsWith("Hide_"))
                {
                    AddIgnoreModifier(roots[i], affectChildren: true);
                }
            }

            // Ignore the entity's own capsule collider so it never cuts a hole at spawn
            if (entityObj != null)
            {
                AddIgnoreModifier(entityObj, affectChildren: true);
            }
        }

        private static void AddIgnoreModifier(GameObject obj, bool affectChildren)
        {
            NavMeshModifier modifier = obj.GetComponent<NavMeshModifier>();
            if (modifier == null)
            {
                modifier = obj.AddComponent<NavMeshModifier>();
            }

            modifier.ignoreFromBuild = true;
            modifier.applyToChildren = affectChildren;
        }

        private static void BakeAndPersistNavMesh(Scene scene, Transform[] waypoints, GameObject entityObj, Vector3 entitySpawn)
        {
            GameObject navMeshObj = FindRootObjectByName(scene, "House_NavMesh");
            if (navMeshObj == null)
            {
                navMeshObj = new GameObject("House_NavMesh");
            }

            NavMeshSurface surface = navMeshObj.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = navMeshObj.AddComponent<NavMeshSurface>();
            }

            surface.agentTypeID = 0; // Humanoid
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.RemoveData();

            // Build with custom agent dimensions (0.4 radius fits cleanly through 1.0 m doorways)
            // without modifying ProjectSettings/NavMeshAreas.asset.
            NavMeshBuildSettings buildSettings = surface.GetBuildSettings();
            buildSettings.agentRadius = 0.4f;
            buildSettings.agentHeight = 1.9f;
            buildSettings.agentClimb = 0.4f;
            buildSettings.agentSlope = 45.0f;
            buildSettings.overrideVoxelSize = true;
            buildSettings.voxelSize = 0.1f;

            List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
            NavMeshModifier[] modifiers = Object.FindObjectsByType<NavMeshModifier>(FindObjectsSortMode.None);
            for (int i = 0; i < modifiers.Length; i++)
            {
                NavMeshModifier mod = modifiers[i];
                if (mod.ignoreFromBuild)
                {
                    markups.Add(new NavMeshBuildMarkup
                    {
                        root = mod.transform,
                        ignoreFromBuild = true,
                        overrideArea = false,
                        area = mod.area,
                        applyToChildren = mod.applyToChildren,
                        overrideGenerateLinks = mod.overrideGenerateLinks,
                        generateLinks = mod.generateLinks
                    });
                }
            }

            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
            Bounds worldBounds = new Bounds(new Vector3(0.0f, 3.0f, 5.0f), new Vector3(120.0f, 20.0f, 120.0f));
            NavMeshBuilder.CollectSources(
                worldBounds,
                surface.layerMask,
                surface.useGeometry,
                surface.defaultArea,
                markups,
                sources);

            NavMeshData data = NavMeshBuilder.BuildNavMeshData(
                buildSettings,
                sources,
                worldBounds,
                navMeshObj.transform.position,
                navMeshObj.transform.rotation);

            if (data == null)
            {
                Debug.LogError("[NavMesh] BuildNavMeshData returned null.");
                return;
            }

            data.name = "House_NavMeshData";
            EnsureFolderExists(NavMeshFolder);

            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(NavMeshAssetPath);
            }

            AssetDatabase.CreateAsset(data, NavMeshAssetPath);
            AssetDatabase.SaveAssets();

            NavMeshData persistedData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath);
            surface.navMeshData = persistedData;
            SerializedObject soSurface = new SerializedObject(surface);
            SerializedProperty dataProp = soSurface.FindProperty("m_NavMeshData");
            if (dataProp != null)
            {
                dataProp.objectReferenceValue = persistedData;
                soSurface.ApplyModifiedPropertiesWithoutUndo();
            }
            surface.AddData();

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            int triangleCount = triangulation.indices != null ? triangulation.indices.Length / 3 : 0;
            Debug.Log($"[NavMesh] triangles: {triangleCount}");
            if (triangleCount == 0)
            {
                Debug.LogError("[NavMesh] Baked NavMesh has 0 triangles.");
            }

            // Verify waypoints (relocate any slightly off-mesh waypoint to the nearest valid point)
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                if (NavMesh.SamplePosition(waypoints[i].position, out NavMeshHit wpHit, 1.5f, NavMesh.AllAreas))
                {
                    if ((wpHit.position - waypoints[i].position).sqrMagnitude > 0.01f)
                    {
                        waypoints[i].position = wpHit.position;
                    }
                }
                else
                {
                    Debug.LogWarning($"[NavMesh] Waypoint '{waypoints[i].name}' at {waypoints[i].position} is off the NavMesh.");
                }
            }

            // Verify key house areas
            VerifyPointOnNavMesh("Entrance hall", new Vector3(-1.0f, 0.0f, 2.2f));
            VerifyPointOnNavMesh("Living room", new Vector3(-2.5f, 0.0f, 6.8f));
            VerifyPointOnNavMesh("Kitchen", new Vector3(3.5f, 0.0f, 7.0f));
            VerifyPointOnNavMesh("Back hallway", new Vector3(3.5f, 0.0f, 2.8f));
            VerifyPointOnNavMesh("Stairs", new Vector3(-5.0f, 1.6f, 3.26f));

            // Verify & warp entity spawn onto the NavMesh
            if (NavMesh.SamplePosition(entitySpawn, out NavMeshHit spawnHit, 1.5f, NavMesh.AllAreas))
            {
                entityObj.transform.position = spawnHit.position;
                NavMeshAgent agent = entityObj.GetComponent<NavMeshAgent>();
                if (agent != null)
                {
                    agent.Warp(spawnHit.position);
                }
            }
            else
            {
                Debug.LogWarning($"[NavMesh] Entity spawn at {entitySpawn} is off the NavMesh.");
            }
        }

        private static void VerifyPointOnNavMesh(string areaName, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out _, 1.5f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"[NavMesh] Area '{areaName}' at {point} is off the NavMesh.");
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

        private static void CreateHidingSpot(string name, string displayName, Vector3 position, float yaw, Material mat)
        {
            const float width = 1.1f;
            const float depth = 0.9f;
            const float height = 2.1f;
            const float wall = 0.08f;

            GameObject root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0.0f, yaw, 0.0f));

            // Back, left, right, top (front at local +Z is open doorway frame for entering)
            CreateBox("Back", root.transform, new Vector3(0.0f, height * 0.5f, -(depth * 0.5f)), new Vector3(width, height, wall), mat);
            CreateBox("Left", root.transform, new Vector3(-(width * 0.5f), height * 0.5f, 0.0f), new Vector3(wall, height, depth), mat);
            CreateBox("Right", root.transform, new Vector3(width * 0.5f, height * 0.5f, 0.0f), new Vector3(wall, height, depth), mat);
            CreateBox("Top", root.transform, new Vector3(0.0f, height, 0.0f), new Vector3(width + wall, wall, depth + wall), mat);

            // Two slightly parted front doors create a realistic peek gap from inside
            CreateBox("Door_Left", root.transform, new Vector3(-0.34f, height * 0.48f, depth * 0.46f), new Vector3(0.36f, height * 0.92f, 0.06f), mat);
            CreateBox("Door_Right", root.transform, new Vector3(0.34f, height * 0.48f, depth * 0.46f), new Vector3(0.36f, height * 0.92f, 0.06f), mat);

            // Invisible front interaction hitbox so looking anywhere at the front prompts "Hide"
            GameObject interactZone = new GameObject("Front_Interact");
            interactZone.transform.SetParent(root.transform, false);
            interactZone.transform.localPosition = new Vector3(0.0f, height * 0.48f, depth * 0.46f);
            BoxCollider interactBox = interactZone.AddComponent<BoxCollider>();
            interactBox.size = new Vector3(width * 0.95f, height * 0.92f, 0.08f);

            GameObject hidePoint = new GameObject("HidePoint");
            hidePoint.transform.SetParent(root.transform, false);
            hidePoint.transform.localPosition = new Vector3(0.0f, 0.05f, 0.0f);
            hidePoint.transform.localRotation = Quaternion.identity; // looks out through local +Z

            GameObject exitPoint = new GameObject("ExitPoint");
            exitPoint.transform.SetParent(root.transform, false);
            exitPoint.transform.localPosition = new Vector3(0.0f, 0.05f, 0.95f);
            exitPoint.transform.localRotation = Quaternion.identity;

            HidingSpot spot = root.AddComponent<HidingSpot>();
            SerializedObject so = new SerializedObject(spot);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("hidePoint").objectReferenceValue = hidePoint.transform;
            so.FindProperty("exitPoint").objectReferenceValue = exitPoint.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform CreateCheckpointZone(string name, Vector3 triggerCenter, Vector3 triggerSize, Vector3 spawnPosition, string requiredFlag)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetPositionAndRotation(triggerCenter, Quaternion.identity);

            BoxCollider box = obj.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = triggerSize;

            GameObject spawn = new GameObject("SpawnPoint");
            spawn.transform.SetParent(obj.transform, false);
            spawn.transform.position = spawnPosition;
            spawn.transform.rotation = Quaternion.identity;

            CheckpointZone zone = obj.AddComponent<CheckpointZone>();
            SerializedObject so = new SerializedObject(zone);
            so.FindProperty("requiredFlag").stringValue = requiredFlag;
            so.FindProperty("spawnPoint").objectReferenceValue = spawn.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return spawn.transform;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = localScale;
            if (material != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = material;
            }
            return box;
        }

        private static Material LoadOrCreateMaterial(string matName, Color color, float smoothness)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader) { name = matName };
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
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

        private static void RemovePreviousObjects(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                string objName = roots[i].name;
                for (int p = 0; p < CleanupPrefixes.Length; p++)
                {
                    if (objName.StartsWith(CleanupPrefixes[p]))
                    {
                        Object.DestroyImmediate(roots[i]);
                        break;
                    }
                }
            }
        }
    }
}
#endif
